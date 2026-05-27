using LibEvents.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LibEvents.Tests;

public sealed class EventTransitionTests : IAsyncLifetime
{
    private SqliteConnection  _connection = null!;
    private EventsDbContext   _db         = null!;
    private BuildService      _svc        = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<EventsDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db  = new EventsDbContext(options);
        await _db.Database.EnsureCreatedAsync();

        var factory = new TestDbContextFactory(options);
        _svc = new BuildService(factory);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<int> CreateDraftAsync(string name = "Test Event")
    {
        var ev = new GuildEvent { Name = name, Status = EventStatus.Draft };
        _db.GuildEvents.Add(ev);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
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
        await Task.Delay(100);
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
        var draftId     = await CreateDraftAsync("Draft");
        var prepId      = await CreateDraftAsync("Prep");
        await _svc.ActivateEventAsync(prepId);
        var closedId    = await CreateDraftAsync("Closed");
        await _svc.ActivateEventAsync(closedId);
        await _svc.ClosePreparationAsync(closedId);
        await _svc.EndInProgressAsync(closedId);
        await _svc.CloseEventAsync(closedId);
        var cancelledId = await CreateDraftAsync("Cancelled");
        await _svc.ActivateEventAsync(cancelledId);
        await _svc.CancelEventAsync(cancelledId);

        var history = await _svc.GetEventHistoryAsync();
        var ids     = history.Select(e => e.Id).ToHashSet();

        Assert.Contains(closedId, ids);
        Assert.Contains(cancelledId, ids);
        Assert.DoesNotContain(draftId, ids);
        Assert.DoesNotContain(prepId, ids);
    }
}

// ── Test helper: IDbContextFactory using a fixed SqliteConnection ─────────────

file sealed class TestDbContextFactory(DbContextOptions<EventsDbContext> options)
    : Microsoft.EntityFrameworkCore.IDbContextFactory<EventsDbContext>
{
    public EventsDbContext CreateDbContext() => new(options);
}
