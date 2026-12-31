using Microsoft.EntityFrameworkCore;
using Salon.Contracts;
using Salon.Domain;

namespace Salon.Application.Services;

public class ReservationsService(IAppDbContext db, IClock clock)
{
    public async Task<List<ReservationDto>> ListAsync(DateOnly date, CancellationToken ct)
    {
        var rows = await Query().AsNoTracking().Where(r => r.ReservationDate == date).OrderBy(r => r.StartTime).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public Task<ReservationDto> CreateAsync(SaveReservationRequest request, CancellationToken ct) => SaveAsync(null, request, ct);

    public Task<ReservationDto> UpdateAsync(int id, SaveReservationRequest request, CancellationToken ct) => SaveAsync(id, request, ct);

    private async Task<ReservationDto> SaveAsync(int? id, SaveReservationRequest request, CancellationToken ct)
    {
        if (request.Date == default) throw AppException.BadRequest("InvalidDate");
        string notes = Check.Text(request.Notes, "Notes", 500);
        var serviceIds = (request.ServiceIds ?? []).Distinct().ToList();
        if (serviceIds.Count > 20) throw AppException.BadRequest("TooManyServices");

        await using var tx = await db.BeginTransactionAsync(ct);

        // Two people booking the same stylist on the same day take turns, so both cannot pass the overlap check.
        await db.LockAsync($"reservation:{request.StylistId}:{request.Date:yyyyMMdd}", ct);

        Reservation reservation;
        if (id is null)
        {
            reservation = new Reservation { CreatedAt = clock.Now };
            db.Reservations.Add(reservation);
        }
        else
        {
            reservation = await db.Reservations.Include(r => r.Services).FirstOrDefaultAsync(r => r.Id == id, ct)
                ?? throw AppException.NotFound("ReservationNotFound");
            if (reservation.Status != ReservationStatus.Booked) throw AppException.Conflict("OnlyBookedEdit");
        }

        if (!await db.Stylists.AnyAsync(s => s.Id == request.StylistId && s.IsActive, ct)) throw AppException.BadRequest("StylistNotFound");
        if (request.ClientId is { } clientId && !await db.Clients.AnyAsync(c => c.Id == clientId, ct)) throw AppException.BadRequest("ClientNotFound");

        var services = await db.Services.AsNoTracking().Where(s => serviceIds.Contains(s.Id)).ToListAsync(ct);
        if (services.Count != serviceIds.Count) throw AppException.BadRequest("ServiceNotFound");
        int duration = services.Sum(s => s.DurationMin);
        if (duration <= 0) duration = Reservation.DefaultDurationMin;

        var sameDay = await db.Reservations.AsNoTracking()
            .Where(r => r.StylistId == request.StylistId && r.ReservationDate == request.Date && r.Id != reservation.Id)
            .ToListAsync(ct);
        var clash = sameDay.FirstOrDefault(r => r.HoldsTheSlot && r.Overlaps(request.Time, duration));
        if (clash is not null) throw AppException.Conflict("StylistBusy", clash.StartTime.ToString("HH:mm"));

        reservation.ReservationDate = request.Date;
        reservation.StartTime = new TimeOnly(request.Time.Hour, request.Time.Minute);
        reservation.DurationMin = duration;
        reservation.StylistId = request.StylistId;
        reservation.ClientId = request.ClientId;
        reservation.Notes = notes;
        reservation.Services.RemoveAll(s => !serviceIds.Contains(s.ServiceId));
        foreach (int serviceId in serviceIds.Where(sid => reservation.Services.All(s => s.ServiceId != sid)))
            reservation.Services.Add(new ReservationService { ServiceId = serviceId });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return ToDto(await Query().AsNoTracking().FirstAsync(r => r.Id == reservation.Id, ct));
    }

    /// <summary>Cancels a booked reservation or marks it as a no-show.</summary>
    public async Task SetStatusAsync(int id, ReservationStatus status, CancellationToken ct)
    {
        if (status is not (ReservationStatus.Cancelled or ReservationStatus.NoShow)) throw AppException.BadRequest("InvalidStatus");
        var reservation = await db.Reservations.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw AppException.NotFound("ReservationNotFound");
        if (reservation.Status != ReservationStatus.Booked) throw AppException.Conflict("OnlyBookedChange");
        reservation.Status = status;
        await db.SaveChangesAsync(ct);
    }

    private IQueryable<Reservation> Query() =>
        db.Reservations.Include(r => r.Stylist).Include(r => r.Client).Include(r => r.Services).ThenInclude(s => s.Service);

    private static ReservationDto ToDto(Reservation r) => new()
    {
        Id = r.Id,
        Date = r.ReservationDate,
        Time = r.StartTime,
        DurationMin = r.DurationMin,
        StylistId = r.StylistId,
        StylistName = r.Stylist?.Name ?? "",
        ClientId = r.ClientId,
        ClientName = r.Client?.Name,
        ServiceIds = r.Services.Select(s => s.ServiceId).ToList(),
        ServiceNames = r.Services.Select(s => s.Service?.Name ?? "").Where(n => n != "").ToList(),
        Notes = r.Notes,
        Status = r.Status,
    };
}
