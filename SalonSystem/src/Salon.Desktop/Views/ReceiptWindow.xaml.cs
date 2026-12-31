using System.Windows;
using System.Windows.Controls;
using Salon.Contracts;
using Salon.Desktop.Services;

namespace Salon.Desktop.Views;

/// <summary>Shown after a sale: the receipt, with a button to print it.</summary>
public partial class ReceiptWindow : Window
{
    public ReceiptWindow(SaleDto sale)
    {
        InitializeComponent();
        SalonName.Text = App.Config.SalonName;
        Number.Text = Loc.T("receipt_number", sale.Id);
        When.Text = sale.CreatedAt.ToString("yyyy-MM-dd HH:mm");
        ClientLine.Text = $"{Loc.T("client")}: {(sale.ClientId is null ? Loc.T("walkIn") : sale.ClientName)}";
        StylistLine.Text = $"{Loc.T("stylist")}: {sale.StylistName}";
        StylistLine.Visibility = sale.StylistName.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        CashierLine.Text = $"{Loc.T("receipt_cashier")}: {sale.CashierName}";
        Lines.ItemsSource = sale.Items.Select(i => new { Name = i.Qty > 1 ? $"{i.Name} × {i.Qty}" : i.Name, Amount = Fmt.Money(i.Amount) }).ToList();
        Subtotal.Text = Fmt.Money(sale.Subtotal);
        Discount.Text = "−" + Fmt.Money(sale.Discount);
        DiscountRow.Visibility = sale.Discount > 0 ? Visibility.Visible : Visibility.Collapsed;
        Total.Text = Fmt.Money(sale.Total);
        TotalLabel.Text = $"{Loc.T("total")} ({Loc.T("pay_" + sale.PaymentMethod)})";
    }

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() == true) dialog.PrintVisual(Receipt, Number.Text);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
