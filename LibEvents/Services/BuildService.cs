using LibEvents.Data;
using LibEvents.Entities;
using Microsoft.EntityFrameworkCore;

namespace LibEvents.Services;

public class BuildService
{
    private readonly IDbContextFactory<EventsDbContext> _factory;

    public BuildService(IDbContextFactory<EventsDbContext> factory)
        => _factory = factory;

    // ── Builds ───────────────────────────────────────────────────────────────

    public async Task<List<Build>> GetBuildsAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Builds.OrderBy(b => b.Name).ToListAsync();
    }

    public async Task<Build?> GetBuildByIdAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Builds.FindAsync(id);
    }

    public async Task<Build> CreateBuildAsync(Build build)
    {
        EnforceSlotRules(build);
        await using var db = await _factory.CreateDbContextAsync();
        db.Builds.Add(build);
        await db.SaveChangesAsync();
        return build;
    }

    public async Task UpdateBuildAsync(Build build)
    {
        EnforceSlotRules(build);
        await using var db = await _factory.CreateDbContextAsync();
        await db.Builds
            .Where(b => b.Id == build.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(b => b.Name,          build.Name)
                .SetProperty(b => b.Description,   build.Description)
                .SetProperty(b => b.HeadItemId,    build.HeadItemId)
                .SetProperty(b => b.ChestItemId,   build.ChestItemId)
                .SetProperty(b => b.BootsItemId,   build.BootsItemId)
                .SetProperty(b => b.CapeItemId,    build.CapeItemId)
                .SetProperty(b => b.BagItemId,     build.BagItemId)
                .SetProperty(b => b.MainHandItemId, build.MainHandItemId)
                .SetProperty(b => b.IsTwoHanded,   build.IsTwoHanded)
                .SetProperty(b => b.OffHandItemId,  build.OffHandItemId)
                .SetProperty(b => b.PotionItemId,   build.PotionItemId)
                .SetProperty(b => b.PotionQuantity, build.PotionQuantity)
                .SetProperty(b => b.FoodItemId,    build.FoodItemId)
                .SetProperty(b => b.FoodQuantity,  build.FoodQuantity)
                .SetProperty(b => b.MountItemId,   build.MountItemId)
                .SetProperty(b => b.Extra1ItemId,  build.Extra1ItemId)
                .SetProperty(b => b.Extra2ItemId,  build.Extra2ItemId)
                .SetProperty(b => b.Extra3ItemId,  build.Extra3ItemId)
                .SetProperty(b => b.Extra4ItemId,  build.Extra4ItemId));
    }

    public async Task DeleteBuildAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();

        // BuildGroupSlot.BuildId es RESTRICT — hay que eliminar los slots primero
        await db.BuildGroupSlots
            .Where(s => s.BuildId == id)
            .ExecuteDeleteAsync();

        // EventParticipant.BuildId es SetNull — lo hacemos explícito porque
        // ExecuteDeleteAsync no activa el cascade de EF Core
        await db.EventParticipants
            .Where(p => p.BuildId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.BuildId, (int?)null));

        await db.Builds
            .Where(b => b.Id == id)
            .ExecuteDeleteAsync();
    }

    // ── BuildGroups ──────────────────────────────────────────────────────────

    public async Task<List<BuildGroup>> GetGroupsAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.BuildGroups
            .Include(g => g.Slots)
            .ThenInclude(s => s.Build)
            .OrderBy(g => g.Name)
            .ToListAsync();
    }

    public async Task<BuildGroup> CreateGroupAsync(BuildGroup group)
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.BuildGroups.Add(group);
        await db.SaveChangesAsync();
        return group;
    }

    public async Task UpdateGroupAsync(BuildGroup group)
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.BuildGroups.Update(group);
        await db.SaveChangesAsync();
    }

    public async Task DeleteGroupAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        await db.BuildGroups.Where(g => g.Id == id).ExecuteDeleteAsync();
    }

    /// <summary>
    /// Crea o actualiza un grupo junto con su lista completa de slots.
    /// Si <paramref name="group"/>.Id == 0 → INSERT; de lo contrario → UPDATE
    /// (los slots anteriores se eliminan y se reemplazan por los nuevos).
    /// </summary>
    public async Task SaveGroupWithSlotsAsync(BuildGroup group, List<BuildGroupSlot> slots)
    {
        await using var db = await _factory.CreateDbContextAsync();

        bool isNew = group.Id == 0;

        if (isNew)
        {
            // Crear grupo limpio (sin navs cargadas para evitar conflictos de tracking)
            var newGroup = new BuildGroup { Name = group.Name };
            db.BuildGroups.Add(newGroup);
            await db.SaveChangesAsync();
            group.Id = newGroup.Id;
        }
        else
        {
            // ExecuteUpdateAsync bypasses change-tracking (no conflicto con los Slots cargados)
            await db.BuildGroups
                .Where(g => g.Id == group.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(g => g.Name, group.Name));

            await db.BuildGroupSlots
                .Where(s => s.BuildGroupId == group.Id)
                .ExecuteDeleteAsync();
        }

        foreach (var (slot, i) in slots.Select((s, i) => (s, i)))
        {
            slot.BuildGroupId = group.Id;
            slot.SortOrder    = i;
            db.BuildGroupSlots.Add(slot);
        }

        await db.SaveChangesAsync();
    }

    // ── GuildEvents ──────────────────────────────────────────────────────────

    public async Task<List<GuildEvent>> GetEventsAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.GuildEvents
            .Include(e => e.BuildGroup)
                .ThenInclude(g => g!.Slots)
                    .ThenInclude(s => s.Build)
            .Include(e => e.Participants)
                .ThenInclude(p => p.Build)
            // Activos primero, luego plantillas ordenadas por nombre
            .OrderBy(e =>
                e.Status == EventStatus.Preparation
                || e.Status == EventStatus.Running
                || e.Status == EventStatus.Paused
                || e.Status == EventStatus.Finished ? 0 : 1)
            .ThenByDescending(e => e.ScheduledAt)
            .ThenBy(e => e.Name)
            .ToListAsync();
    }

    /// <summary>
    /// Eventos finalizados (Closed) o cancelados — historial completo.
    /// Más recientes primero según ScheduledAt, luego por Id.
    /// </summary>
    public async Task<List<GuildEvent>> GetEventHistoryAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.GuildEvents
            .Include(e => e.BuildGroup)
                .ThenInclude(g => g!.Slots)
                    .ThenInclude(s => s.Build)
            .Include(e => e.Participants)
                .ThenInclude(p => p.Build)
            .Where(e => e.Status == EventStatus.Closed || e.Status == EventStatus.Cancelled)
            .OrderByDescending(e => e.ScheduledAt)
            .ThenByDescending(e => e.Id)
            .ToListAsync();
    }

    public async Task<GuildEvent> CreateEventAsync(GuildEvent ev)
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.GuildEvents.Add(ev);
        await db.SaveChangesAsync();
        return ev;
    }

    public async Task UpdateEventAsync(GuildEvent ev)
    {
        await using var db = await _factory.CreateDbContextAsync();
        // ExecuteUpdateAsync evita rastrear el grafo completo (BuildGroup, Slots,
        // Participants) y no choca con cambios hechos por otros DbContexts.
        await db.GuildEvents
            .Where(e => e.Id == ev.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Name,            ev.Name)
                .SetProperty(e => e.Description,     ev.Description)
                .SetProperty(e => e.Status,           ev.Status)
                .SetProperty(e => e.ScheduledAt,      ev.ScheduledAt)
                .SetProperty(e => e.BuildGroupId,     ev.BuildGroupId)
                .SetProperty(e => e.DiscordMessageId, ev.DiscordMessageId)
                .SetProperty(e => e.DiscordChannelId,     ev.DiscordChannelId)
                .SetProperty(e => e.InProgressStartedAt,  ev.InProgressStartedAt)
                .SetProperty(e => e.ElapsedBeforePause,   ev.ElapsedBeforePause)
                .SetProperty(e => e.CancelledFromStatus,  ev.CancelledFromStatus)
                .SetProperty(e => e.CancelledElapsedTime, ev.CancelledElapsedTime));
    }

    public async Task DeleteEventAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        await db.GuildEvents.Where(e => e.Id == id).ExecuteDeleteAsync();
    }

    // ── Transiciones de estado ───────────────────────────────────────────────

    /// <summary>Draft → Preparation. Establece ScheduledAt si se indica.</summary>
    public async Task ActivateEventAsync(int eventId, DateTime? scheduledAt = null)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var ev = await db.GuildEvents.FindAsync(eventId)
            ?? throw new InvalidOperationException($"Evento {eventId} no encontrado.");
        if (ev.Status != EventStatus.Draft)
            throw new InvalidOperationException($"Solo se puede activar un evento en Draft (actual: {ev.Status}).");

        await db.GuildEvents
            .Where(e => e.Id == eventId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status,      EventStatus.Preparation)
                .SetProperty(e => e.ScheduledAt, scheduledAt ?? ev.ScheduledAt));
    }

    /// <summary>Preparation → Running. Inicia el cronómetro.</summary>
    public async Task ClosePreparationAsync(int eventId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var ev = await db.GuildEvents.FindAsync(eventId)
            ?? throw new InvalidOperationException($"Evento {eventId} no encontrado.");
        if (ev.Status != EventStatus.Preparation)
            throw new InvalidOperationException($"Solo se puede cerrar preparación desde Preparation (actual: {ev.Status}).");

        var now = DateTime.UtcNow;
        await db.GuildEvents
            .Where(e => e.Id == eventId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status,              EventStatus.Running)
                .SetProperty(e => e.InProgressStartedAt, now));
    }

    /// <summary>Running → Paused. Acumula el tiempo transcurrido en ElapsedBeforePause.</summary>
    public async Task PauseEventAsync(int eventId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var ev = await db.GuildEvents.FindAsync(eventId)
            ?? throw new InvalidOperationException($"Evento {eventId} no encontrado.");
        if (ev.Status != EventStatus.Running)
            throw new InvalidOperationException($"Solo se puede pausar un evento en Running (actual: {ev.Status}).");

        var accumulated = ev.ElapsedBeforePause
            + (DateTime.UtcNow - (ev.InProgressStartedAt ?? DateTime.UtcNow));

        await db.GuildEvents
            .Where(e => e.Id == eventId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status,              EventStatus.Paused)
                .SetProperty(e => e.ElapsedBeforePause,  accumulated)
                .SetProperty(e => e.InProgressStartedAt, (DateTime?)null));
    }

    /// <summary>Paused → Running. Reinicia InProgressStartedAt.</summary>
    public async Task ResumeEventAsync(int eventId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var ev = await db.GuildEvents.FindAsync(eventId)
            ?? throw new InvalidOperationException($"Evento {eventId} no encontrado.");
        if (ev.Status != EventStatus.Paused)
            throw new InvalidOperationException($"Solo se puede reanudar un evento en Paused (actual: {ev.Status}).");

        await db.GuildEvents
            .Where(e => e.Id == eventId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status,              EventStatus.Running)
                .SetProperty(e => e.InProgressStartedAt, DateTime.UtcNow));
    }

    /// <summary>Running/Paused → Finished. Congela el cronómetro con el tiempo final.</summary>
    public async Task EndInProgressAsync(int eventId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var ev = await db.GuildEvents.FindAsync(eventId)
            ?? throw new InvalidOperationException($"Evento {eventId} no encontrado.");
        if (ev.Status != EventStatus.Running && ev.Status != EventStatus.Paused)
            throw new InvalidOperationException($"Solo se puede finalizar InProgress desde Running o Paused (actual: {ev.Status}).");

        var finalElapsed = ev.ElapsedBeforePause;
        if (ev.InProgressStartedAt is { } start)
            finalElapsed += DateTime.UtcNow - start;

        await db.GuildEvents
            .Where(e => e.Id == eventId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status,              EventStatus.Finished)
                .SetProperty(e => e.ElapsedBeforePause,  finalElapsed)
                .SetProperty(e => e.InProgressStartedAt, (DateTime?)null));
    }

    /// <summary>Finished → Closed. Mueve el evento al historial.</summary>
    public async Task CloseEventAsync(int eventId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var ev = await db.GuildEvents.FindAsync(eventId)
            ?? throw new InvalidOperationException($"Evento {eventId} no encontrado.");
        if (ev.Status != EventStatus.Finished)
            throw new InvalidOperationException($"Solo se puede cerrar un evento en Finished (actual: {ev.Status}).");

        await db.GuildEvents
            .Where(e => e.Id == eventId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status, EventStatus.Closed));
    }

    /// <summary>ANY → Cancelled. Preserva snapshot del estado previo y tiempo transcurrido.</summary>
    public async Task CancelEventAsync(int eventId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var ev = await db.GuildEvents.FindAsync(eventId)
            ?? throw new InvalidOperationException($"Evento {eventId} no encontrado.");
        if (ev.Status == EventStatus.Cancelled)
            throw new InvalidOperationException("El evento ya está cancelado.");
        if (ev.Status == EventStatus.Closed)
            throw new InvalidOperationException("No se puede cancelar un evento ya cerrado.");

        var prevStatus = ev.Status;
        TimeSpan? cancelledElapsed = null;

        if (ev.Status == EventStatus.Running
         || ev.Status == EventStatus.Paused
         || ev.Status == EventStatus.Finished)
        {
            var elapsed = ev.ElapsedBeforePause;
            if (ev.InProgressStartedAt is { } start)
                elapsed += DateTime.UtcNow - start;
            cancelledElapsed = elapsed;
        }

        await db.GuildEvents
            .Where(e => e.Id == eventId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status,               EventStatus.Cancelled)
                .SetProperty(e => e.InProgressStartedAt,  (DateTime?)null)
                .SetProperty(e => e.CancelledFromStatus,  prevStatus)
                .SetProperty(e => e.CancelledElapsedTime, cancelledElapsed));
    }

    // ── EventParticipants ────────────────────────────────────────────────────

    public async Task<List<EventParticipant>> GetParticipantsAsync(int eventId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.EventParticipants
            .Include(p => p.Build)
            .Where(p => p.EventId == eventId)
            .OrderBy(p => p.JoinedAt)
            .ToListAsync();
    }

    // ── Reglas de slots ──────────────────────────────────────────────────────

    private static void EnforceSlotRules(Build b)
    {
        // Arma 2H: OffHand debe quedar vacío.
        if (b.IsTwoHanded)
            b.OffHandItemId = null;

        // Consumibles: cantidad dentro del rango 1–10.
        b.PotionQuantity = Math.Clamp(b.PotionQuantity, 1, 10);
        b.FoodQuantity   = Math.Clamp(b.FoodQuantity,   1, 10);

        // Si no hay ítem en el slot, limpiar cantidad.
        if (b.PotionItemId is null) b.PotionQuantity = 1;
        if (b.FoodItemId   is null) b.FoodQuantity   = 1;
    }
}
