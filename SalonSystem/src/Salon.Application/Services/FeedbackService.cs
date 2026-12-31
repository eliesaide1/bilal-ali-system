using Microsoft.EntityFrameworkCore;
using Salon.Contracts;
using Salon.Domain;

namespace Salon.Application.Services;

/// <summary>What the API remembers between two checks of the website. One for the whole running API.</summary>
public class FeedbackSyncState
{
    /// <summary>Only one check runs at a time (the background check and "Refresh" in the program can coincide).</summary>
    public SemaphoreSlim Gate { get; } = new(1, 1);

    /// <summary>The website's marker at the last complete check. Sent back to ask "anything new since then?".</summary>
    public string Marker { get; set; } = "";
    public int EmptyAnswers { get; set; }
    public DateTime? LastCheckedAt { get; set; }
    public string? LastError { get; set; }
}

/// <summary>
/// Notes and complaints from the feedback page of the website: collecting them into the database,
/// and showing them to the admin.
/// </summary>
public class FeedbackService(IAppDbContext db, ICurrentUser current, IClock clock, IFeedbackInbox inbox, FeedbackSyncState state)
{
    /// <summary>What the website answers as marker while it has never received a message.</summary>
    private const string NoMarker = "none";

    // ---------- reading (admin) ----------

    public async Task<PagedResult<FeedbackDto>> ListAsync(int page, int pageSize, bool unreadOnly, CancellationToken ct)
    {
        current.RequireAdmin();
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var query = db.Feedback.AsNoTracking();
        if (unreadOnly) query = query.Where(f => !f.IsRead);

        int total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(f => f.SubmittedAt).ThenByDescending(f => f.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);
        return new PagedResult<FeedbackDto>(items.Select(ToDto).ToList(), total, page, pageSize);
    }

    public async Task<FeedbackSummaryDto> SummaryAsync(CancellationToken ct)
    {
        current.RequireAdmin();
        var newest = await db.Feedback.AsNoTracking().OrderByDescending(f => f.Id)
            .Select(f => new { f.Id, f.FirstName, f.LastName, f.Kind })
            .FirstOrDefaultAsync(ct);
        return new FeedbackSummaryDto
        {
            Unread = await db.Feedback.CountAsync(f => !f.IsRead, ct),
            NewestId = newest?.Id ?? 0,
            NewestName = newest is null ? "" : $"{newest.FirstName} {newest.LastName}",
            NewestKind = newest?.Kind ?? FeedbackKind.Feedback,
            Connected = inbox.IsConfigured,
            LastCheckedAt = state.LastCheckedAt,
            LastError = state.LastError,
        };
    }

    public async Task<FeedbackDto> SetReadAsync(int id, bool read, CancellationToken ct)
    {
        current.RequireAdmin();
        var feedback = await db.Feedback.FirstOrDefaultAsync(f => f.Id == id, ct) ?? throw AppException.NotFound("FeedbackNotFound");
        feedback.MarkRead(read, clock.Now, current.UserName);
        await db.SaveChangesAsync(ct);
        return ToDto(feedback);
    }

    /// <summary>"Refresh" in the program: checks the website right now. A failure is reported in the summary, not thrown.</summary>
    public async Task<FeedbackSummaryDto> CollectNowAsync(CancellationToken ct)
    {
        current.RequireAdmin();
        try
        {
            await CollectAsync(full: true, ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            // Already kept in state.LastError, which the summary shows.
        }
        return await SummaryAsync(ct);
    }

    // ---------- collecting from the website ----------

    /// <summary>
    /// Saves what is waiting on the website, then tells the website to delete its copies.
    /// Called by the API itself every few seconds, so there is no user to check here.
    /// </summary>
    /// <param name="full">True: look at everything waiting. False: first ask whether anything arrived since the last check.</param>
    /// <returns>How many new messages were saved.</returns>
    public async Task<int> CollectAsync(bool full, CancellationToken ct)
    {
        if (!inbox.IsConfigured) return 0;
        await state.Gate.WaitAsync(ct);
        try
        {
            int added = 0;
            string since = full ? "" : state.Marker;
            for (int round = 0; round < 20; round++)
            {
                FeedbackBatch batch = await inbox.FetchAsync(since, ct);
                if (!batch.Changed) break;

                var incoming = batch.Items.Where(i => i.Id is { Length: > 0 and <= 64 }).DistinctBy(i => i.Id).ToList();
                var ids = incoming.Select(i => i.Id!).ToList();
                var known = await db.Feedback.Where(f => ids.Contains(f.RemoteId)).Select(f => f.RemoteId).ToListAsync(ct);
                foreach (var item in incoming.Where(i => !known.Contains(i.Id!)))
                {
                    if (ToEntity(item) is not { } feedback) continue;
                    db.Feedback.Add(feedback);
                    added++;
                }
                await db.SaveChangesAsync(ct);

                // Only now, with everything safely in the database, may the website delete its copies.
                if (ids.Count > 0) await inbox.AcknowledgeAsync(ids, ct);
                if (batch.More && ids.Count > 0)
                {
                    since = "";
                    continue;
                }

                // The marker is trusted once the message it names has been seen here. (The website's storage can
                // take a moment to list a brand-new message; until it does, the next check simply looks again.)
                state.EmptyAnswers = ids.Count == 0 ? state.EmptyAnswers + 1 : 0;
                if (batch.Marker == NoMarker || ids.Contains(batch.Marker) || state.EmptyAnswers >= 4
                    || await db.Feedback.AnyAsync(f => f.RemoteId == batch.Marker, ct))
                {
                    state.Marker = batch.Marker;
                    state.EmptyAnswers = 0;
                }
                break;
            }
            state.LastCheckedAt = clock.Now;
            state.LastError = null;
            return added;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            state.LastCheckedAt = clock.Now;
            state.LastError = ex is OperationCanceledException ? "The website did not answer in time." : ex.Message;
            throw;
        }
        finally
        {
            state.Gate.Release();
        }
    }

    /// <summary>The website checks the form too, but what arrives from outside is checked again and cut to the column sizes.</summary>
    private Feedback? ToEntity(IncomingFeedback item)
    {
        string firstName = Clean(item.FirstName, 60), lastName = Clean(item.LastName, 60);
        string phone = Clean(item.Phone, 20), message = Clean(item.Message, 2000, keepLines: true);
        if (firstName.Length == 0 || lastName.Length == 0 || phone.Length == 0 || message.Length == 0) return null;

        DateTime now = clock.Now;
        DateTime submitted = item.SubmittedAt?.ToLocalTime().DateTime ?? now;
        submitted = new DateTime(submitted.Ticks - submitted.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Unspecified);
        return new Feedback
        {
            RemoteId = item.Id!,
            Kind = string.Equals(item.Kind, "complaint", StringComparison.OrdinalIgnoreCase) ? FeedbackKind.Complaint : FeedbackKind.Feedback,
            FirstName = firstName,
            LastName = lastName,
            Phone = phone,
            Message = message,
            Language = item.Language == "ar" ? "ar" : "en",
            SubmittedAt = submitted > now ? now : submitted,
            ReceivedAt = now,
        };
    }

    private static string Clean(string? value, int max, bool keepLines = false)
    {
        var text = new string((value ?? "").Where(c => !char.IsControl(c) || (keepLines && c == '\n')).ToArray()).Trim();
        return text.Length <= max ? text : text[..max];
    }

    private static FeedbackDto ToDto(Feedback f) => new()
    {
        Id = f.Id,
        Kind = f.Kind,
        FirstName = f.FirstName,
        LastName = f.LastName,
        Phone = f.Phone,
        Message = f.Message,
        Language = f.Language,
        SubmittedAt = f.SubmittedAt,
        IsRead = f.IsRead,
        ReadAt = f.ReadAt,
        ReadByName = f.ReadByName,
    };
}
