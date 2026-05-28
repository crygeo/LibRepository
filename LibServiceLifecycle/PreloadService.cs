namespace LibServiceLifecycle;

/// <summary>
/// Servicio orquestador de precarga de servicios.
///
/// Responsabilidad única: arrancar los servicios  en el orden correcto y
/// reportar el progreso agregado durante el startup de la aplicación.
///
/// Ciclo de vida:
///   OnStartAsync falla si cualquier servicio hoja falla — la excepción se propaga
///   y la base transiciona a Faulted.
///   OnStopAsync detiene los tres en paralelo (todos son independientes al parar).
/// </summary>
public sealed class PreloadService : ServiceBase
{
    public override string ServiceName => "GameDataPreloadService";

    private readonly IService[] _services;
    public PreloadService(IService[] services)
    {
        // Propagar cambios de progreso de los hijos al progreso agregado.
        // StateChanged se usa como proxy porque los servicios no tienen un evento
        // ProgressChanged dedicado; la vista consultará Progress en cada StateChanged.
        
        ArgumentNullException.ThrowIfNull(services);
        _services = services;

        foreach (var service in services)
        {
            service.StateChanged      += (_, _) => UpdateAggregatedProgress();
            service.ProgressChanged   += (_, _) => UpdateAggregatedProgress();
        }
    }


    protected override async Task OnStartAsync(
        CancellationToken ct)
    {
        SetProgress(0);

        var total = _services.Length;

        if (total == 0)
        {
            SetProgress(100);
            return;
        }

        for (var i = 0; i < total; i++)
        {
            ct.ThrowIfCancellationRequested();

            var service = _services[i];

            await service.StartAsync(ct)
                .ConfigureAwait(false);

            UpdateAggregatedProgress();
        }

        SetProgress(100);
    }

    // ── Shutdown ─────────────────────────────────────────────

    protected override async Task OnStopAsync(
        CancellationToken ct)
    {
        var tasks = _services
            .Select(x => x.StopAsync(ct));

        await Task
            .WhenAll(tasks)
            .ConfigureAwait(false);

        SetProgress(0);
    }

    // ── Eventos ──────────────────────────────────────────────

    private void OnChildStateChanged(
        object? sender,
        EventArgs e)
    {
        UpdateAggregatedProgress();
    }

    // ── Progress aggregation ─────────────────────────────────

    private void UpdateAggregatedProgress()
    {
        if (_services.Length == 0)
        {
            SetProgress(100);
            return;
        }

        var total = 0d;
        foreach (var service in _services)
        {
            total += service.State == ServiceState.On
                ? 100               // servicio completado → vale 100
                : service.Progress ?? 0;
        }

        SetProgress((int)Math.Round(total / _services.Length));
    }

    
}