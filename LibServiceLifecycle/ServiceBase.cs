namespace LibServiceLifecycle;

/// <summary>
/// Clase base para todos los servicios del ecosistema Albion.
///
/// Responsabilidades:
///   • Máquina de estados (Off ↔ On, Relog, Faulted) con transiciones atómicas.
///   • Propagación de excepciones → Faulted con <see cref="ServiceFaultedException"/>.
///   • Reporte de progreso (0–100) thread-safe para barras de inicio.
///
/// Contrato con subclases:
///   • Implementar <see cref="OnStartAsync"/> / <see cref="OnStopAsync"/> (lógica real).
///   • Llamar <see cref="SetProgress"/> dentro de esas fases para actualizar la barra.
///   • <see cref="OnRelogAsync"/> por defecto hace Stop→Start; sobreescribir si el servicio
///     puede reconectarse sin reinicio completo.
///   • No gestionar el estado directamente — delegar siempre en la base.
///
/// Thread-safety:
///   Las transiciones de estado usan un lock privado; el progreso usa volatile.
///   <see cref="StateChanged"/> puede dispararse desde cualquier hilo.
/// </summary>
public abstract class ServiceBase : IService
{
    private readonly object _stateLock = new();
    private volatile int    _progress;

    // ── IAlbionService: propiedades ───────────────────────────────────────────

    public abstract string ServiceName { get; }

    public ServiceState State { get; private set; } = ServiceState.Off;

    public int? Progress => State is ServiceState.Starting
                                  or ServiceState.Stopping
                                  or ServiceState.Relogging
                              ? _progress
                              : null;

    public event EventHandler<ServiceStateChangedArgs>? StateChanged;
    public event EventHandler?                          ProgressChanged;

    // ── IAlbionService: transiciones públicas ─────────────────────────────────

    public async Task StartAsync(CancellationToken ct = default)
    {
        GuardAndTransition(required: ServiceState.Off, next: ServiceState.Starting);
        await RunPhase(OnStartAsync, successState: ServiceState.On, ct).ConfigureAwait(false);
    }

    public async Task StopAsync(CancellationToken ct = default)
    {
        GuardAndTransition(required: ServiceState.On, next: ServiceState.Stopping);
        await RunPhase(OnStopAsync, successState: ServiceState.Off, ct).ConfigureAwait(false);
    }

    public async Task RelogAsync(CancellationToken ct = default)
    {
        GuardAndTransition(required: ServiceState.On, next: ServiceState.Relogging);
        await RunPhase(OnRelogAsync, successState: ServiceState.On, ct).ConfigureAwait(false);
    }

    public void ResetFault()
    {
        lock (_stateLock)
        {
            if (State is not ServiceState.Faulted)
                throw new InvalidOperationException(
                    $"[{ServiceName}] ResetFault sólo es válido en estado Faulted (estado actual: {State}).");
        }

        Transition(ServiceState.Off);
    }

    // ── Extensión para subclases ──────────────────────────────────────────────

    protected abstract Task OnStartAsync(CancellationToken ct);
    protected abstract Task OnStopAsync (CancellationToken ct);

    /// <summary>
    /// Relog por defecto: Stop seguido de Start.
    /// Sobreescribir en servicios que puedan reconectarse sin reinicio completo
    /// (e.g. servicios de red que sólo necesitan restablecer el socket).
    /// </summary>
    protected virtual async Task OnRelogAsync(CancellationToken ct)
    {
        await OnStopAsync(ct).ConfigureAwait(false);
        SetProgress(0);
        await OnStartAsync(ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Reporta el progreso actual (0–100). Thread-safe; llamar desde OnStartAsync / OnStopAsync.
    /// El valor es visible en <see cref="Progress"/> sólo mientras el servicio está en una
    /// fase activa (Starting, Stopping, Relogging).
    /// </summary>
    protected void SetProgress(int value)
    {
        _progress = Math.Clamp(value, 0, 100);
        ProgressChanged?.Invoke(this, EventArgs.Empty);
    }

    // ── Internals ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Verifica que el estado actual sea <paramref name="required"/> y transiciona
    /// atómicamente a <paramref name="next"/>. Lanza si la precondición no se cumple.
    /// </summary>
    private void GuardAndTransition(ServiceState required, ServiceState next)
    {
        lock (_stateLock)
        {
            if (State != required)
                throw new InvalidOperationException(
                    $"[{ServiceName}] No se puede pasar a {next}: se requiere {required}, estado actual: {State}.");
        }

        Transition(next);
    }

    /// <summary>
    /// Ejecuta una fase de ciclo de vida. En caso de éxito transiciona a
    /// <paramref name="successState"/>; en caso de cancelación vuelve a Off;
    /// en caso de excepción transiciona a Faulted y relanza como
    /// <see cref="ServiceFaultedException"/>.
    /// </summary>
    private async Task RunPhase(
        Func<CancellationToken, Task> phase,
        ServiceState                  successState,
        CancellationToken             ct)
    {
        SetProgress(0);
        try
        {
            await phase(ct).ConfigureAwait(false);
            SetProgress(100);
            Transition(successState);
        }
        catch (OperationCanceledException)
        {
            // Cancelación limpia — no es un fallo, simplemente volvemos a Off.
            Transition(ServiceState.Off);
            throw;
        }
        catch (ServiceFaultedException)
        {
            // Ya es una ServiceFaultedException (relog con stop+start que falló):
            // no envolver de nuevo.
            Transition(ServiceState.Faulted);
            throw;
        }
        catch (Exception ex)
        {
            Transition(ServiceState.Faulted);
            throw new ServiceFaultedException(ServiceName, ex);
        }
    }

    private void Transition(ServiceState next)
    {
        ServiceState prev;
        lock (_stateLock)
        {
            prev  = State;
            State = next;
        }

        StateChanged?.Invoke(this, new ServiceStateChangedArgs(prev, next));
    }
}
