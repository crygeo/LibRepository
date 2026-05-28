namespace LibServiceLifecycle;

/// <summary>
/// Estados del ciclo de vida de un servicio.
///
/// Transiciones válidas:
///   Off      → Starting  (StartAsync)
///   Starting → On        (completado sin error)
///   On       → Stopping  (StopAsync)
///   Stopping → Off       (completado sin error)
///   On       → Relogging (RelogAsync)
///   Relogging→ On        (completado sin error)
///   Cualquier fase activa → Faulted (excepción no manejada)
///   Faulted  → Off       (ResetFault)
/// </summary>
public enum ServiceState
{
    Off,
    Starting,
    On,
    Stopping,
    Relogging,
    Faulted
}

