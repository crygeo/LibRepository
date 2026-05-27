# Event State Machine & History — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Redesign `EventStatus` into a full state machine (Draft → Preparation → Running ↔ Paused → Finished → Closed) with elapsed-time tracking, cancellation snapshots, and a history query for closed/cancelled events.

**Architecture:** The enum is replaced in-place with a flat list of all reachable states; transition methods live in `BuildService` alongside existing event CRUD. New `GuildEvent` fields store the running timer state (accumulated elapsed + current period start) and a cancellation snapshot. No new service class is needed — YAGNI.

**Tech Stack:** .NET 9 / C# 13, EF Core 9 + SQLite, xUnit 2.9.2. DB schema migrations are manual SQL (EnsureCreated pattern); the SQL for v7 is documented in Task 7 for the consumer app (MainApp) to apply.

---

## State Machine Reference

```
Draft
  └─[Activate]──────────────────► Preparation
                                      ├─[ClosePrep]──► Running ◄─[Resume]─┐
                                      │                  └─[Pause]─────────► Paused
                                      │                  └─[EndInProgress]─► Finished
                                      │                                         └─[CloseEvent]──► Closed
                                      └─[Cancel]──────────────────────────────────────────────► Cancelled
                                                         [Cancel] available from any state
```

**Enum mapping (old → new int values):**

| Old name    | Old int | New name    | New int |
|-------------|---------|-------------|---------|
| Open        | 0       | Preparation | 1       |
| Closed      | 1       | Draft       | 0       |
| Cancelled   | 2       | Closed      | 5       |
| Completed   | 3       | Cancelled   | 6       |
| _(new)_     |         | Running     | 2       |
| _(new)_     |         | Paused      | 3       |
| _(new)_     |         | Finished    | 4       |

---

## File Map

| Action  | File                                               | Responsibility                                    |
|---------|----------------------------------------------------|---------------------------------------------------|
| Modify  | `LibEvents/Entities/EventStatus.cs`                | Replace enum with 7 values                        |
| Modify  | `LibEvents/Entities/GuildEvent.cs`                 | Add 4 timer/snapshot fields                       |
| Modify  | `LibEvents/Data/EventsDbContext.cs`                | Configure new fields in `OnModelCreating`         |
| Modify  | `LibEvents/Services/BuildService.cs`               | Update ordering, UpdateEventAsync, add transitions |
| Create  | `LibEvents.Tests/LibEvents.Tests.csproj`           | Test project for LibEvents                        |
| Create  | `LibEvents.Tests/GlobalUsings.cs`                  | `global using Xunit;`                             |
| Create  | `LibEvents.Tests/EventTransitionTests.cs`          | Unit tests for all transition methods             |
| Doc     | SQL migration (Task 7)                             | v7 schema for consumer app (MainApp)              |

---

## Task 1: Redesign EventStatus Enum

**Files:**
- Modify: `LibEvents/Entities/EventStatus.cs`

- [ ] **Step 1: Replace the enum**

Replace the entire file content:

```csharp
namespace LibEvents.Entities;

public enum EventStatus
{
    Draft       = 0,   // Plantilla, sin participantes ni fecha
    Preparation = 1,   // Activo — suscripciones abiertas (era Open)
    Running     = 2,   // InProgress — cronómetro activo
    Paused      = 3,   // InProgress — cronómetro pausado
    Finished    = 4,   // InProgress terminado — esperando cierre manual
    Closed      = 5,   // Cerrado definitivamente (era Completed)
    Cancelled   = 6,   // Cancelado desde cualquier estado
}
```

- [ ] **Step 2: Verify build (expect errors — fix in next tasks)**

```
dotnet build LibEvents/LibEvents.csproj
```

Expected: compile errors in `BuildService.cs` referencing `EventStatus.Open`, `EventStatus.Closed`. These are fixed in Task 4.

---

## Task 2: Add Timer and Snapshot Fields to GuildEvent

**Files:**
- Modify: `LibEvents/Entities/GuildEvent.cs`

- [ ] **Step 1: Add the 4 new fields after the Discord section**

Add to `LibEvents/Entities/GuildEvent.cs`, after line 38 (`public bool IsPublished => ...`):

```csharp
    // ── Fase 4: State Machine ────────────────────────────────────────────────

    /// <summary>
    /// Momento UTC en que empezó el período Running actual.
    /// Null cuando no está en Running (Draft, Preparation, Paused, Finished, Closed, Cancelled).
    /// </summary>
    public DateTime? InProgressStartedAt { get; set; }

    /// <summary>
    /// Tiempo acumulado antes de la última pausa.
    /// TotalElapsed = ElapsedBeforePause + (UtcNow - InProgressStartedAt) [si Running]
    ///              = ElapsedBeforePause                                   [si Paused/Finished/Closed]
    /// </summary>
    public TimeSpan ElapsedBeforePause { get; set; } = TimeSpan.Zero;

    /// <summary>Estado en el que estaba el evento al ser cancelado. Null si no es Cancelled.</summary>
    public EventStatus? CancelledFromStatus { get; set; }

    /// <summary>
    /// Tiempo transcurrido del cronómetro en el momento de la cancelación.
    /// Null si el evento fue cancelado antes de entrar a Running.
    /// </summary>
    public TimeSpan? CancelledElapsedTime { get; set; }
```

- [ ] **Step 2: Verify file compiles**

```
dotnet build LibEvents/LibEvents.csproj
```

Expected: same errors as before in `BuildService.cs` (not introduced here).

---

## Task 3: Configure New Fields in EF Core

**Files:**
- Modify: `LibEvents/Data/EventsDbContext.cs`

- [ ] **Step 1: Add configuration for the 4 new fields**

In `EventsDbContext.cs`, inside `mb.Entity<GuildEvent>(b => { ... })`, add after the line `b.Ignore(x => x.IsPublished);`:

```csharp
            b.Property(x => x.InProgressStartedAt).IsRequired(false);
            b.Property(x => x.ElapsedBeforePause)
             .HasDefaultValue(TimeSpan.Zero)
             .HasConversion(
                 v => v.ToString("c"),
                 v => TimeSpan.Parse(v));
            b.Property(x => x.CancelledFromStatus)
             .HasConversion<int?>()
             .IsRequired(false);
            b.Property(x => x.CancelledElapsedTime)
             .IsRequired(false)
             .HasConversion(
                 v => v.HasValue ? v.Value.ToString("c") : null,
                 v => v != null ? TimeSpan.Parse(v) : (TimeSpan?)null);
```

- [ ] **Step 2: Verify build**

```
dotnet build LibEvents/LibEvents.csproj
```

Expected: same pre-existing errors in `BuildService.cs`, no new errors.

---

## Task 4: Update BuildService — Ordering and UpdateEventAsync

**Files:**
- Modify: `LibEvents/Services/BuildService.cs`

- [ ] **Step 1: Fix the ordering in GetEventsAsync (line ~157)**

Replace:
```csharp
            .OrderBy(e => e.Status == EventStatus.Open ? 0 : 1)
```
With:
```csharp
            .OrderBy(e =>
                e.Status is EventStatus.Preparation
                         or EventStatus.Running
                         or EventStatus.Paused
                         or EventStatus.Finished ? 0 : 1)
```

- [ ] **Step 2: Add a GetEventHistoryAsync method** 

Add after `GetEventsAsync`, before `CreateEventAsync`:

```csharp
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
```

- [ ] **Step 3: Extend UpdateEventAsync to sync new fields**

In `UpdateEventAsync`, the `ExecuteUpdateAsync` call currently ends at:
```csharp
                .SetProperty(e => e.DiscordChannelId, ev.DiscordChannelId));
```
Replace that closing `);` to add the 4 new properties:
```csharp
                .SetProperty(e => e.DiscordChannelId,    ev.DiscordChannelId)
                .SetProperty(e => e.InProgressStartedAt, ev.InProgressStartedAt)
                .SetProperty(e => e.ElapsedBeforePause,  ev.ElapsedBeforePause)
                .SetProperty(e => e.CancelledFromStatus, ev.CancelledFromStatus)
                .SetProperty(e => e.CancelledElapsedTime, ev.CancelledElapsedTime));
```

- [ ] **Step 4: Verify the project now compiles clean**

```
dotnet build LibEvents/LibEvents.csproj
```

Expected: **0 errors, 0 warnings**.

---

## Task 5: Add State Transition Methods to BuildService

**Files:**
- Modify: `LibEvents/Services/BuildService.cs`

Add all six methods after `DeleteEventAsync`. Each method validates the precondition guard before writing.

- [ ] **Step 1: Add ActivateEventAsync**

```csharp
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
```

- [ ] **Step 2: Add ClosePreparationAsync**

```csharp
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
```

- [ ] **Step 3: Add PauseEventAsync**

```csharp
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
```

- [ ] **Step 4: Add ResumeEventAsync**

```csharp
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
```

- [ ] **Step 5: Add EndInProgressAsync**

```csharp
    /// <summary>Running/Paused → Finished. Congela el cronómetro con el tiempo final.</summary>
    public async Task EndInProgressAsync(int eventId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var ev = await db.GuildEvents.FindAsync(eventId)
            ?? throw new InvalidOperationException($"Evento {eventId} no encontrado.");
        if (ev.Status is not (EventStatus.Running or EventStatus.Paused))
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
```

- [ ] **Step 6: Add CloseEventAsync**

```csharp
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
```

- [ ] **Step 7: Add CancelEventAsync**

```csharp
    /// <summary>ANY → Cancelled. Preserva snapshot del estado previo y tiempo transcurrido.</summary>
    public async Task CancelEventAsync(int eventId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var ev = await db.GuildEvents.FindAsync(eventId)
            ?? throw new InvalidOperationException($"Evento {eventId} no encontrado.");
        if (ev.Status == EventStatus.Cancelled)
            throw new InvalidOperationException("El evento ya está cancelado.");
        if (ev.Status is EventStatus.Closed)
            throw new InvalidOperationException("No se puede cancelar un evento ya cerrado.");

        var prevStatus = ev.Status;
        TimeSpan? cancelledElapsed = null;

        if (ev.Status is EventStatus.Running or EventStatus.Paused or EventStatus.Finished)
        {
            var elapsed = ev.ElapsedBeforePause;
            if (ev.InProgressStartedAt is { } start)
                elapsed += DateTime.UtcNow - start;
            cancelledElapsed = elapsed;
        }

        await db.GuildEvents
            .Where(e => e.Id == eventId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status,              EventStatus.Cancelled)
                .SetProperty(e => e.InProgressStartedAt, (DateTime?)null)
                .SetProperty(e => e.CancelledFromStatus, prevStatus)
                .SetProperty(e => e.CancelledElapsedTime, cancelledElapsed));
    }
```

- [ ] **Step 8: Verify clean build**

```
dotnet build LibEvents/LibEvents.csproj
```

Expected: **0 errors, 0 warnings**.

---

## Task 6: Create LibEvents.Tests Project

**Files:**
- Create: `LibEvents.Tests/LibEvents.Tests.csproj`
- Create: `LibEvents.Tests/GlobalUsings.cs`
- Create: `LibEvents.Tests/EventTransitionTests.cs`

- [ ] **Step 1: Create the .csproj**

Create `LibEvents.Tests/LibEvents.Tests.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk"        Version="17.12.0" />
    <PackageReference Include="xunit"                         Version="2.9.2"   />
    <PackageReference Include="xunit.runner.visualstudio"     Version="2.8.2"   />
    <PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="9.0.5" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\LibEvents\LibEvents.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 2: Create GlobalUsings.cs**

Create `LibEvents.Tests/GlobalUsings.cs`:

```csharp
global using Xunit;
global using LibEvents.Entities;
global using LibEvents.Services;
```

- [ ] **Step 3: Add project to solution**

```
dotnet sln LibSolutions.sln add LibEvents.Tests/LibEvents.Tests.csproj
```

- [ ] **Step 4: Write failing tests for state transitions**

Create `LibEvents.Tests/EventTransitionTests.cs`:

```csharp
using LibEvents.Data;
using Microsoft.EntityFrameworkCore;

namespace LibEvents.Tests;

public sealed class EventTransitionTests : IAsyncLifetime
{
    private EventsDbContext _db = null!;
    private BuildService    _svc = null!;

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<EventsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db  = new EventsDbContext(options);
        var factory = new TestDbContextFactory(options);
        _svc = new BuildService(factory);
        await _db.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<int> CreateDraftAsync(string name = "Test Event")
    {
        var ev = new GuildEvent { Name = name, Status = EventStatus.Draft };
        _db.GuildEvents.Add(ev);
        await _db.SaveChangesAsync();
        return ev.Id;
    }

    private async Task<GuildEvent> ReloadAsync(int id)
        => await _db.GuildEvents.AsNoTracking().FirstAsync(e => e.Id == id);

    // ── Activate ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Activate_FromDraft_SetsPreparation()
    {
        var id = await CreateDraftAsync();
        await _svc.ActivateEventAsync(id);
        var ev = await ReloadAsync(id);
        Assert.Equal(EventStatus.Preparation, ev.Status);
    }

    [Fact]
    public async Task Activate_FromPreparation_Throws()
    {
        var id = await CreateDraftAsync();
        await _svc.ActivateEventAsync(id);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _svc.ActivateEventAsync(id));
    }

    // ── ClosePreparation ──────────────────────────────────────────────────────

    [Fact]
    public async Task ClosePreparation_FromPreparation_SetsRunningAndStartsTimer()
    {
        var id = await CreateDraftAsync();
        await _svc.ActivateEventAsync(id);
        var before = DateTime.UtcNow;
        await _svc.ClosePreparationAsync(id);
        var ev = await ReloadAsync(id);
        Assert.Equal(EventStatus.Running, ev.Status);
        Assert.NotNull(ev.InProgressStartedAt);
        Assert.True(ev.InProgressStartedAt >= before);
    }

    [Fact]
    public async Task ClosePreparation_FromDraft_Throws()
    {
        var id = await CreateDraftAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => _svc.ClosePreparationAsync(id));
    }

    // ── Pause ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Pause_FromRunning_SetsPausedAndAccumulatesElapsed()
    {
        var id = await CreateDraftAsync();
        await _svc.ActivateEventAsync(id);
        await _svc.ClosePreparationAsync(id);
        await Task.Delay(100);   // let a tiny bit of time pass
        await _svc.PauseEventAsync(id);
        var ev = await ReloadAsync(id);
        Assert.Equal(EventStatus.Paused, ev.Status);
        Assert.Null(ev.InProgressStartedAt);
        Assert.True(ev.ElapsedBeforePause > TimeSpan.Zero);
    }

    [Fact]
    public async Task Pause_FromPaused_Throws()
    {
        var id = await CreateDraftAsync();
        await _svc.ActivateEventAsync(id);
        await _svc.ClosePreparationAsync(id);
        await _svc.PauseEventAsync(id);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _svc.PauseEventAsync(id));
    }

    // ── Resume ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Resume_FromPaused_SetsRunningAndSetsStartedAt()
    {
        var id = await CreateDraftAsync();
        await _svc.ActivateEventAsync(id);
        await _svc.ClosePreparationAsync(id);
        await _svc.PauseEventAsync(id);
        var before = DateTime.UtcNow;
        await _svc.ResumeEventAsync(id);
        var ev = await ReloadAsync(id);
        Assert.Equal(EventStatus.Running, ev.Status);
        Assert.NotNull(ev.InProgressStartedAt);
        Assert.True(ev.InProgressStartedAt >= before);
    }

    // ── EndInProgress ─────────────────────────────────────────────────────────

    [Fact]
    public async Task EndInProgress_FromRunning_SetsFinishedAndFreezesElapsed()
    {
        var id = await CreateDraftAsync();
        await _svc.ActivateEventAsync(id);
        await _svc.ClosePreparationAsync(id);
        await Task.Delay(50);
        await _svc.EndInProgressAsync(id);
        var ev = await ReloadAsync(id);
        Assert.Equal(EventStatus.Finished, ev.Status);
        Assert.Null(ev.InProgressStartedAt);
        Assert.True(ev.ElapsedBeforePause > TimeSpan.Zero);
    }

    [Fact]
    public async Task EndInProgress_FromPaused_SetsFinished()
    {
        var id = await CreateDraftAsync();
        await _svc.ActivateEventAsync(id);
        await _svc.ClosePreparationAsync(id);
        await _svc.PauseEventAsync(id);
        await _svc.EndInProgressAsync(id);
        var ev = await ReloadAsync(id);
        Assert.Equal(EventStatus.Finished, ev.Status);
    }

    // ── CloseEvent ────────────────────────────────────────────────────────────

    [Fact]
    public async Task CloseEvent_FromFinished_SetsClosed()
    {
        var id = await CreateDraftAsync();
        await _svc.ActivateEventAsync(id);
        await _svc.ClosePreparationAsync(id);
        await _svc.EndInProgressAsync(id);
        await _svc.CloseEventAsync(id);
        var ev = await ReloadAsync(id);
        Assert.Equal(EventStatus.Closed, ev.Status);
    }

    [Fact]
    public async Task CloseEvent_FromRunning_Throws()
    {
        var id = await CreateDraftAsync();
        await _svc.ActivateEventAsync(id);
        await _svc.ClosePreparationAsync(id);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _svc.CloseEventAsync(id));
    }

    // ── Cancel ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Cancel_FromPreparation_SetsCancelledWithSnapshot()
    {
        var id = await CreateDraftAsync();
        await _svc.ActivateEventAsync(id);
        await _svc.CancelEventAsync(id);
        var ev = await ReloadAsync(id);
        Assert.Equal(EventStatus.Cancelled, ev.Status);
        Assert.Equal(EventStatus.Preparation, ev.CancelledFromStatus);
        Assert.Null(ev.CancelledElapsedTime);
    }

    [Fact]
    public async Task Cancel_FromRunning_PreservesElapsedTimeSnapshot()
    {
        var id = await CreateDraftAsync();
        await _svc.ActivateEventAsync(id);
        await _svc.ClosePreparationAsync(id);
        await Task.Delay(50);
        await _svc.CancelEventAsync(id);
        var ev = await ReloadAsync(id);
        Assert.Equal(EventStatus.Cancelled, ev.Status);
        Assert.Equal(EventStatus.Running, ev.CancelledFromStatus);
        Assert.NotNull(ev.CancelledElapsedTime);
        Assert.True(ev.CancelledElapsedTime > TimeSpan.Zero);
    }

    [Fact]
    public async Task Cancel_FromClosed_Throws()
    {
        var id = await CreateDraftAsync();
        await _svc.ActivateEventAsync(id);
        await _svc.ClosePreparationAsync(id);
        await _svc.EndInProgressAsync(id);
        await _svc.CloseEventAsync(id);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _svc.CancelEventAsync(id));
    }

    // ── History ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetEventHistoryAsync_ReturnsOnlyClosedAndCancelled()
    {
        var draftId  = await CreateDraftAsync("Draft");
        var prepId   = await CreateDraftAsync("Prep");
        await _svc.ActivateEventAsync(prepId);
        var closedId = await CreateDraftAsync("Closed");
        await _svc.ActivateEventAsync(closedId);
        await _svc.ClosePreparationAsync(closedId);
        await _svc.EndInProgressAsync(closedId);
        await _svc.CloseEventAsync(closedId);
        var cancelledId = await CreateDraftAsync("Cancelled");
        await _svc.ActivateEventAsync(cancelledId);
        await _svc.CancelEventAsync(cancelledId);

        var history = await _svc.GetEventHistoryAsync();
        var ids = history.Select(e => e.Id).ToHashSet();

        Assert.Contains(closedId, ids);
        Assert.Contains(cancelledId, ids);
        Assert.DoesNotContain(draftId, ids);
        Assert.DoesNotContain(prepId, ids);
    }
}

// ── Test helper: IDbContextFactory using fixed options ─────────────────────

file sealed class TestDbContextFactory(DbContextOptions<EventsDbContext> options)
    : Microsoft.EntityFrameworkCore.IDbContextFactory<EventsDbContext>
{
    public EventsDbContext CreateDbContext() => new(options);
}
```

- [ ] **Step 5: Run tests — expect all to fail**

```
dotnet test LibEvents.Tests/LibEvents.Tests.csproj -v normal
```

Expected: build errors (BuildService doesn't have the new methods yet — they get added in Task 5, so if done in order, this should already pass). If running tasks out of order: verify 0 build errors first, then run tests.

---

## Task 7: V7 Schema Migration SQL (Documentation for MainApp)

This plan lives in LibEvents (library). The actual database and migration runner live in the consumer app (MainApp / Albion App). After releasing this version of LibEvents, the MainApp must apply:

```sql
-- ── v7: Event State Machine ────────────────────────────────────────────────
-- Run inside a transaction. PRAGMA user_version must match the app's schema
-- version guard before this script runs.

BEGIN TRANSACTION;

-- 1. Remap existing Status int values to new enum
UPDATE GuildEvents SET Status = CASE
  WHEN Status = 0 THEN 1   -- Open(0)      → Preparation(1)
  WHEN Status = 1 THEN 0   -- Closed(1)    → Draft(0)
  WHEN Status = 2 THEN 6   -- Cancelled(2) → Cancelled(6)
  WHEN Status = 3 THEN 5   -- Completed(3) → Closed(5)
  ELSE 0
END;

-- 2. Add new columns
ALTER TABLE GuildEvents ADD COLUMN InProgressStartedAt  TEXT;
ALTER TABLE GuildEvents ADD COLUMN ElapsedBeforePause   TEXT NOT NULL DEFAULT '00:00:00';
ALTER TABLE GuildEvents ADD COLUMN CancelledFromStatus  INTEGER;
ALTER TABLE GuildEvents ADD COLUMN CancelledElapsedTime TEXT;

PRAGMA user_version = 7;
COMMIT;
```

No action required in LibEvents for this task — just preserve this SQL block as reference.

---

## Task 8: Run All Tests and Commit

**Files:** none (verification + git)

- [ ] **Step 1: Run full test suite**

```
dotnet test LibEvents.Tests/LibEvents.Tests.csproj -v normal
```

Expected output:
```
Test Run Successful.
Total tests: 15
     Passed: 15
```

- [ ] **Step 2: Verify full solution build**

```
dotnet build LibSolutions.sln
```

Expected: **0 errors**.

- [ ] **Step 3: Commit**

```
git add LibEvents/Entities/EventStatus.cs
git add LibEvents/Entities/GuildEvent.cs
git add LibEvents/Data/EventsDbContext.cs
git add LibEvents/Services/BuildService.cs
git add LibEvents.Tests/
git add docs/superpowers/plans/2026-05-27-event-state-machine-phase4.md
git commit -m "feat(LibEvents): Phase 4 — event state machine + history

- Redesign EventStatus: Draft/Preparation/Running/Paused/Finished/Closed/Cancelled
- Add GuildEvent timer fields: InProgressStartedAt, ElapsedBeforePause
- Add GuildEvent snapshot fields: CancelledFromStatus, CancelledElapsedTime
- Add 6 transition methods on BuildService (Activate, ClosePrep, Pause, Resume, EndInProgress, Close, Cancel)
- Add GetEventHistoryAsync (Closed + Cancelled events)
- Add LibEvents.Tests with 15 transition unit tests
- Document v7 SQLite migration SQL for consumer app

Co-Authored-By: Claude Sonnet 4.6 <noreply@anthropic.com>"
```

---

## Self-Review

**Spec coverage:**
- ✅ Draft → Preparation (activate, auto)
- ✅ Preparation → Running (ClosePreparationAsync)
- ✅ Running ↔ Paused (Pause/Resume)
- ✅ Running/Paused → Finished (EndInProgressAsync)
- ✅ Finished → Closed (CloseEventAsync — button enabled only from Finished)
- ✅ Cancel from any state except Closed
- ✅ Cancellation snapshot (CancelledFromStatus + CancelledElapsedTime)
- ✅ Cronómetro (not countdown): ElapsedBeforePause + InProgressStartedAt pattern
- ✅ History: GetEventHistoryAsync returns Closed + Cancelled
- ✅ All events preserved (no delete on transition)
- ✅ DB migration SQL documented

**Placeholder scan:** No TBD/TODO/placeholder present.

**Type consistency:** All method signatures use `int eventId`. `EventStatus` enum values used consistently. `TimeSpan`/`DateTime?` types match between entity, EF config, and service methods.
