using Microsoft.EntityFrameworkCore;
using Salon.Contracts;
using Salon.Domain;

namespace Salon.Application.Services;

/// <summary>
/// Stylists, services, products and clients.
/// Everyone can read them; only the admin can change stylists, services and products.
/// Staff never receive product costs or stylist commission rates.
/// </summary>
public class CatalogService(IAppDbContext db, ICurrentUser current)
{
    // ---------- stylists ----------

    public async Task<List<StylistDto>> ListStylistsAsync(CancellationToken ct) =>
        (await db.Stylists.AsNoTracking().OrderBy(s => s.Name).ToListAsync(ct)).Select(ToDto).ToList();

    public Task<StylistDto> CreateStylistAsync(StylistDto dto, CancellationToken ct) => SaveStylistAsync(new Stylist(), dto, isNew: true, ct);

    public async Task<StylistDto> UpdateStylistAsync(int id, StylistDto dto, CancellationToken ct)
    {
        current.RequireAdmin();
        var entity = await db.Stylists.FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw AppException.NotFound("StylistNotFound");
        return await SaveStylistAsync(entity, dto, isNew: false, ct);
    }

    private async Task<StylistDto> SaveStylistAsync(Stylist entity, StylistDto dto, bool isNew, CancellationToken ct)
    {
        current.RequireAdmin();
        entity.Name = Check.Text(dto.Name, "Name", 120, required: true);
        entity.Phone = Check.Text(dto.Phone, "Phone", 40);
        entity.CommissionPct = Check.Money(dto.CommissionPct ?? 0, "CommissionPct", 100);
        entity.IsActive = dto.IsActive;
        if (isNew) db.Stylists.Add(entity);
        await db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    private StylistDto ToDto(Stylist s) => new()
    {
        Id = s.Id,
        Name = s.Name,
        Phone = s.Phone,
        CommissionPct = current.IsAdmin ? s.CommissionPct : null,
        IsActive = s.IsActive,
    };

    // ---------- services ----------

    public async Task<List<ServiceDto>> ListServicesAsync(CancellationToken ct) =>
        (await db.Services.AsNoTracking().OrderBy(s => s.Name).ToListAsync(ct)).Select(ToDto).ToList();

    public Task<ServiceDto> CreateServiceAsync(ServiceDto dto, CancellationToken ct) => SaveServiceAsync(new Service(), dto, isNew: true, ct);

    public async Task<ServiceDto> UpdateServiceAsync(int id, ServiceDto dto, CancellationToken ct)
    {
        current.RequireAdmin();
        var entity = await db.Services.FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw AppException.NotFound("ServiceNotFound");
        return await SaveServiceAsync(entity, dto, isNew: false, ct);
    }

    private async Task<ServiceDto> SaveServiceAsync(Service entity, ServiceDto dto, bool isNew, CancellationToken ct)
    {
        current.RequireAdmin();
        entity.Name = Check.Text(dto.Name, "Name", 120, required: true);
        entity.Price = Check.Money(dto.Price, "Price");
        entity.DurationMin = Check.Range(dto.DurationMin, "DurationMin", 0, 600);
        entity.IsActive = dto.IsActive;
        if (isNew) db.Services.Add(entity);
        await db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    private static ServiceDto ToDto(Service s) => new() { Id = s.Id, Name = s.Name, Price = s.Price, DurationMin = s.DurationMin, IsActive = s.IsActive };

    // ---------- products ----------

    public async Task<List<ProductDto>> ListProductsAsync(CancellationToken ct) =>
        (await db.Products.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct)).Select(ToDto).ToList();

    public Task<ProductDto> CreateProductAsync(ProductDto dto, CancellationToken ct) => SaveProductAsync(new Product(), dto, isNew: true, ct);

    public async Task<ProductDto> UpdateProductAsync(int id, ProductDto dto, CancellationToken ct)
    {
        current.RequireAdmin();
        var entity = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw AppException.NotFound("NotFound");

        // The form was filled from an older copy (for example a sale reduced the stock meanwhile):
        // saving it would silently put the old stock back.
        if (!string.IsNullOrEmpty(dto.RowVersion) && dto.RowVersion != Convert.ToBase64String(entity.RowVersion))
            throw AppException.Conflict("StaleData");
        return await SaveProductAsync(entity, dto, isNew: false, ct);
    }

    private async Task<ProductDto> SaveProductAsync(Product entity, ProductDto dto, bool isNew, CancellationToken ct)
    {
        current.RequireAdmin();
        entity.Name = Check.Text(dto.Name, "Name", 120, required: true);
        entity.Price = Check.Money(dto.Price, "Price");
        entity.Cost = Check.Money(dto.Cost ?? 0, "Cost");
        entity.Stock = Check.Range(dto.Stock, "Stock", 0, 1_000_000);
        entity.LowStockAt = Check.Range(dto.LowStockAt, "LowStockAt", 0, 1_000_000);
        entity.IsActive = dto.IsActive;
        if (isNew) db.Products.Add(entity);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw AppException.Conflict("StaleData");
        }
        return ToDto(entity);
    }

    public ProductDto ToDto(Product p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Price = p.Price,
        Cost = current.IsAdmin ? p.Cost : null,
        Stock = p.Stock,
        LowStockAt = p.LowStockAt,
        IsActive = p.IsActive,
        RowVersion = Convert.ToBase64String(p.RowVersion),
    };

    // ---------- clients (staff can add and edit them too) ----------

    public async Task<List<ClientDto>> ListClientsAsync(CancellationToken ct) =>
        (await db.Clients.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct)).Select(ToDto).ToList();

    public Task<ClientDto> CreateClientAsync(ClientDto dto, CancellationToken ct) => SaveClientAsync(new Client(), dto, isNew: true, ct);

    public async Task<ClientDto> UpdateClientAsync(int id, ClientDto dto, CancellationToken ct)
    {
        var entity = await db.Clients.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw AppException.NotFound("ClientNotFound");
        return await SaveClientAsync(entity, dto, isNew: false, ct);
    }

    private async Task<ClientDto> SaveClientAsync(Client entity, ClientDto dto, bool isNew, CancellationToken ct)
    {
        entity.Name = Check.Text(dto.Name, "Name", 120, required: true);
        entity.Phone = Check.Text(dto.Phone, "Phone", 40);
        entity.Notes = Check.Text(dto.Notes, "Notes", 1000);
        if (isNew) db.Clients.Add(entity);
        await db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    private static ClientDto ToDto(Client c) => new() { Id = c.Id, Name = c.Name, Phone = c.Phone, Notes = c.Notes };
}
