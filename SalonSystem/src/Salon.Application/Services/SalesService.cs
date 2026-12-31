using Microsoft.EntityFrameworkCore;
using Salon.Contracts;
using Salon.Domain;

namespace Salon.Application.Services;

/// <summary>Checkout. Everything happens in one transaction: either the whole sale is saved or nothing is.</summary>
public class SalesService(IAppDbContext db, ICurrentUser current, IClock clock)
{
    public async Task<SaleDto> CreateAsync(CreateSaleRequest request, CancellationToken ct)
    {
        int cashierId = current.RequireUserId();
        var lines = request.Items ?? [];
        if (lines.Count == 0) throw AppException.BadRequest("EmptyBill");
        if (lines.Count > 50) throw AppException.BadRequest("TooManyItems");
        if (lines.Any(l => !Enum.IsDefined(l.Kind))) throw AppException.BadRequest("ItemGone");
        if (!Enum.IsDefined(request.PaymentMethod)) throw AppException.BadRequest("InvalidRequest");

        // The same item sent twice becomes one line.
        var wanted = lines.GroupBy(l => (l.Kind, l.Id)).Select(g => (g.Key.Kind, g.Key.Id, Qty: g.Sum(l => (long)l.Qty))).ToList();
        if (wanted.Any(w => w.Qty is < 1 or > 1000)) throw AppException.BadRequest("QuantityMin");

        await using var tx = await db.BeginTransactionAsync(ct);

        var serviceIds = wanted.Where(w => w.Kind == ItemKind.Service).Select(w => w.Id).ToList();
        var productIds = wanted.Where(w => w.Kind == ItemKind.Product).Select(w => w.Id).ToList();
        var services = await db.Services.AsNoTracking().Where(s => serviceIds.Contains(s.Id) && s.IsActive).ToDictionaryAsync(s => s.Id, ct);
        var products = await db.Products.Where(p => productIds.Contains(p.Id) && p.IsActive).ToDictionaryAsync(p => p.Id, ct);

        // Names and prices always come from the database, never from the client.
        var sale = new Sale { CreatedAt = clock.Now, CashierId = cashierId, CashierName = current.UserName, PaymentMethod = request.PaymentMethod };
        foreach (var w in wanted)
        {
            if (w.Kind == ItemKind.Service)
            {
                if (!services.TryGetValue(w.Id, out var service)) throw AppException.BadRequest("ItemGone");
                sale.Items.Add(new SaleItem { Kind = ItemKind.Service, RefId = service.Id, Name = service.Name, UnitPrice = service.Price, Qty = (int)w.Qty });
            }
            else
            {
                if (!products.TryGetValue(w.Id, out var product)) throw AppException.BadRequest("ItemGone");
                if (product.Stock < w.Qty) throw AppException.Conflict("NotEnoughStock", product.Name);
                product.Stock -= (int)w.Qty;
                sale.Items.Add(new SaleItem { Kind = ItemKind.Product, RefId = product.Id, Name = product.Name, UnitPrice = product.Price, Qty = (int)w.Qty });
            }
        }

        if (request.StylistId is { } stylistId)
        {
            var stylist = await db.Stylists.AsNoTracking().FirstOrDefaultAsync(s => s.Id == stylistId, ct) ?? throw AppException.BadRequest("StylistNotFound");
            sale.StylistId = stylist.Id;
            sale.StylistName = stylist.Name;
            sale.CommissionPct = stylist.CommissionPct;
        }
        else if (serviceIds.Count > 0)
        {
            throw AppException.BadRequest("ChooseStylist");
        }

        if (request.ClientId is { } clientId)
        {
            var client = await db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Id == clientId, ct) ?? throw AppException.BadRequest("ClientNotFound");
            sale.ClientId = client.Id;
            sale.ClientName = client.Name;
        }

        if (request.ReservationId is { } reservationId)
        {
            var reservation = await db.Reservations.FirstOrDefaultAsync(r => r.Id == reservationId, ct);
            if (reservation is null || reservation.Status != ReservationStatus.Booked) throw AppException.Conflict("ReservationClosed");
            reservation.Status = ReservationStatus.Done;
            sale.ReservationId = reservation.Id;
        }

        sale.Subtotal = sale.Items.Sum(i => i.Amount);
        sale.Discount = Math.Round(request.Discount, 2);
        if (sale.Discount < 0 || sale.Discount > sale.Subtotal) throw AppException.BadRequest("DiscountTooBig");
        sale.Total = sale.Subtotal - sale.Discount;

        db.Sales.Add(sale);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another sale or an edit changed the stock of one of these products at the same moment.
            throw AppException.Conflict("StaleData");
        }
        catch (DbUpdateException) when (sale.ReservationId is not null)
        {
            // The unique index on Sales.ReservationId: someone else just paid this reservation.
            throw AppException.Conflict("ReservationClosed");
        }
        await tx.CommitAsync(ct);
        return ToDto(sale);
    }

    public static SaleDto ToDto(Sale s) => new()
    {
        Id = s.Id,
        CreatedAt = s.CreatedAt,
        ClientId = s.ClientId,
        ClientName = s.ClientName,
        StylistId = s.StylistId,
        StylistName = s.StylistName,
        ReservationId = s.ReservationId,
        Items = s.Items.Select(i => new SaleItemDto { Kind = i.Kind, RefId = i.RefId, Name = i.Name, UnitPrice = i.UnitPrice, Qty = i.Qty }).ToList(),
        Subtotal = s.Subtotal,
        Discount = s.Discount,
        Total = s.Total,
        PaymentMethod = s.PaymentMethod,
        CashierName = s.CashierName,
    };
}
