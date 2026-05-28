namespace LibServiceLifecycle;

/// <summary>
/// Contrato público de ciclo de vida para todos los servicios del ecosistema Albion.
///
/// Diseño deliberado:
///   • No contiene lógica de negocio — sólo observabilidad y control de ciclo de vida.
///   • Separado de los contratos de dominio (IItemCatalog, ICategoryLocalizationService…)
///     para no contaminarlos con infraestructura.
///   • Extensible: cualquier servicio nuevo implementa esta interfaz sin tocar AlbionData.
/// </summary>
public interface IService
{
    /// <summary>Nombre legible para logs y UI (e.g. "AlbionData", "GameDataPreloadService").</summary>
    string ServiceName { get; }

    /// <summary>Estado actual del servicio.</summary>
    ServiceState State { get; }

    /// <summary>
    /// Progreso de 0–100 durante las fases activas (Starting, Stopping, Relogging).
    /// <c>null</c> cuando el servicio está en reposo (<see cref="ServiceState.Off"/>,
    /// <see cref="ServiceState.On"/>, <see cref="ServiceState.Faulted"/>).
    /// </summary>
    int? Progress { get; }

    /// <summary>
    /// Notifica cada transición de estado.
    /// Puede dispararse desde un hilo de thread pool — los suscriptores son responsables
    /// de despachar al hilo UI si lo necesitan.
    /// </summary>
    event EventHandler<ServiceStateChangedArgs>? StateChanged;

    /// <summary>
    /// Notifica cada vez que <see cref="Progress"/> cambia de valor.
    /// Puede dispararse desde un hilo de thread pool.
    /// </summary>
    event EventHandler? ProgressChanged;

    /// <summary>Arranca el servicio. Precondición: <see cref="ServiceState.Off"/>.</summary>
    Task StartAsync(CancellationToken ct = default);

    /// <summary>Detiene el servicio. Precondición: <see cref="ServiceState.On"/>.</summary>
    Task StopAsync(CancellationToken ct = default);

    /// <summary>
    /// Reinicia la conexión sin detener el servicio completamente.
    /// Útil cuando el usuario cierra sesión en Albion y vuelve a entrar.
    /// Precondición: <see cref="ServiceState.On"/>.
    /// </summary>
    Task RelogAsync(CancellationToken ct = default);

    /// <summary>
    /// Limpia el estado Faulted y vuelve a <see cref="ServiceState.Off"/>,
    /// listo para llamar a <see cref="StartAsync"/> de nuevo.
    /// </summary>
    void ResetFault();
}
