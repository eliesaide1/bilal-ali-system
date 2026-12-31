using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Salon.Contracts;
using Salon.Desktop.Services;
using Salon.Desktop.Views;
using Salon.Domain;

namespace Salon.Desktop.ViewModels;

public class ProductTile(ProductDto dto)
{
    public ProductDto Dto { get; } = dto;
    public string Name => Dto.Name;
    public decimal Price => Dto.Price;
    public string StockText => Loc.T("co_inStock", Dto.Stock);
    public bool IsLow => Dto.Stock <= Dto.LowStockAt;
    public bool InStock => Dto.Stock > 0;
}

public partial class CartLine(ItemKind kind, int id, string name, decimal price) : ObservableObject
{
    public ItemKind Kind { get; } = kind;
    public int Id { get; } = id;
    public string Name { get; } = name;
    public decimal Price { get; } = price;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Amount))]
    private int _qty = 1;

    public decimal Amount => Price * Qty;
}

/// <summary>The checkout page: pick services and products, take the payment, print the receipt.</summary>
public partial class CheckoutViewModel(CheckoutPrefill? prefill, Action onPrefillUsed) : ViewModelBase
{
    private CheckoutPrefill? _prefill = prefill;
    private bool _loaded;

    public ObservableCollection<CartLine> Cart { get; } = [];
    public List<Option<PaymentMethod>> Methods { get; } = Enum.GetValues<PaymentMethod>().Select(m => new Option<PaymentMethod>(m, Loc.T("pay_" + m))).ToList();

    [ObservableProperty]
    private List<ServiceDto> _services = [];

    [ObservableProperty]
    private List<ProductTile> _products = [];

    [ObservableProperty]
    private List<Option<int?>> _clientOptions = [];

    [ObservableProperty]
    private List<Option<int?>> _stylistOptions = [];

    [ObservableProperty]
    private Option<int?>? _client;

    [ObservableProperty]
    private Option<int?>? _stylist;

    [ObservableProperty]
    private Option<PaymentMethod>? _method;

    [ObservableProperty]
    private string _discountText = "";

    [ObservableProperty]
    private bool _fromReservation = prefill is not null;

    public decimal Subtotal => Cart.Sum(l => l.Amount);
    public decimal Discount => Fmt.TryParseDecimal(DiscountText, out decimal d) ? d : 0;
    public decimal Total => Subtotal - Discount;
    public string CompleteLabel => Loc.T("co_complete", Fmt.Money(Total));
    public bool CartIsEmpty => Cart.Count == 0;
    public bool HasNoServices => _loaded && Services.Count == 0;
    public bool HasNoProducts => _loaded && Products.Count == 0;

    public override Task LoadAsync() => RunAsync(async () =>
    {
        var stylists = await App.Api.GetAsync<List<StylistDto>>("stylists");
        var services = await App.Api.GetAsync<List<ServiceDto>>("services");
        var clients = await App.Api.GetAsync<List<ClientDto>>("clients");
        await LoadProductsAsync();

        Services = services.Where(s => s.IsActive).ToList();
        ClientOptions = [new Option<int?>(null, Loc.T("walkIn")), .. clients.Select(c => new Option<int?>(c.Id, string.IsNullOrEmpty(c.Phone) ? c.Name : $"{c.Name} · {c.Phone}"))];
        StylistOptions =
        [
            new Option<int?>(null, Loc.T("co_noStylist")),
            .. stylists.Where(s => s.IsActive || s.Id == _prefill?.StylistId).Select(s => new Option<int?>(s.Id, s.Name)),
        ];
        Method = Methods[0];
        Client = ClientOptions.FirstOrDefault(c => c.Value == _prefill?.ClientId) ?? ClientOptions[0];
        Stylist = StylistOptions.FirstOrDefault(s => s.Value == _prefill?.StylistId) ?? StylistOptions[0];

        // Coming from a reservation: its services are already on the bill.
        if (_prefill is not null)
            foreach (var service in services.Where(s => _prefill.ServiceIds.Contains(s.Id)))
                Cart.Add(new CartLine(ItemKind.Service, service.Id, service.Name, service.Price));
        _loaded = true;
        OnPropertyChanged(nameof(HasNoServices));
        OnPropertyChanged(nameof(HasNoProducts));
        Recalculate();
    });

    private async Task LoadProductsAsync()
    {
        var products = await App.Api.GetAsync<List<ProductDto>>("products");
        Products = products.Where(p => p.IsActive).Select(p => new ProductTile(p)).ToList();
        OnPropertyChanged(nameof(HasNoProducts));
    }

    partial void OnDiscountTextChanged(string value) => Recalculate();

    private void Recalculate()
    {
        OnPropertyChanged(nameof(Subtotal));
        OnPropertyChanged(nameof(Discount));
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(CompleteLabel));
        OnPropertyChanged(nameof(CartIsEmpty));
        CompleteCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void AddService(ServiceDto service) => Add(ItemKind.Service, service.Id, service.Name, service.Price, int.MaxValue);

    [RelayCommand]
    private void AddProduct(ProductTile product) => Add(ItemKind.Product, product.Dto.Id, product.Name, product.Price, product.Dto.Stock);

    private void Add(ItemKind kind, int id, string name, decimal price, int available)
    {
        var line = Cart.FirstOrDefault(l => l.Kind == kind && l.Id == id);
        if ((line?.Qty ?? 0) + 1 > available)
        {
            Toast.Error(Loc.T("co_onlyInStock", available, name));
            return;
        }
        if (line is null) Cart.Add(new CartLine(kind, id, name, price));
        else line.Qty++;
        Recalculate();
    }

    [RelayCommand]
    private void More(CartLine line)
    {
        int available = line.Kind == ItemKind.Product ? Products.FirstOrDefault(p => p.Dto.Id == line.Id)?.Dto.Stock ?? 0 : int.MaxValue;
        Add(line.Kind, line.Id, line.Name, line.Price, available);
    }

    [RelayCommand]
    private void Less(CartLine line)
    {
        if (line.Qty > 1) line.Qty--;
        else Cart.Remove(line);
        Recalculate();
    }

    private bool CanComplete() => Cart.Count > 0;

    [RelayCommand(CanExecute = nameof(CanComplete))]
    private async Task CompleteAsync()
    {
        if ((DiscountText.Trim().Length > 0 && !Fmt.TryParseDecimal(DiscountText, out _)) || Discount < 0 || Discount > Subtotal)
        {
            Toast.Error(Loc.T("co_discountRange"));
            return;
        }

        SaleDto? sale = null;
        bool ok = await RunAsync(async () =>
        {
            sale = await App.Api.PostAsync<SaleDto>("sales", new CreateSaleRequest
            {
                Items = Cart.Select(l => new SaleLineRequest(l.Kind, l.Id, l.Qty)).ToList(),
                StylistId = Stylist?.Value,
                ClientId = Client?.Value,
                ReservationId = _prefill?.ReservationId,
                Discount = Discount,
                PaymentMethod = Method?.Value ?? PaymentMethod.Cash,
            });
        });
        if (!ok || sale is null) return;

        new ReceiptWindow(sale) { Owner = System.Windows.Application.Current.MainWindow }.ShowDialog();

        // Ready for the next customer.
        _prefill = null;
        onPrefillUsed();
        FromReservation = false;
        Cart.Clear();
        DiscountText = "";
        Client = ClientOptions.FirstOrDefault();
        Stylist = StylistOptions.FirstOrDefault();
        Method = Methods[0];
        Recalculate();
        await RunAsync(LoadProductsAsync);
    }
}
