namespace LibServiceLifecycle;

// <summary>
/// Se lanza cuando un servicio transiciona a <see cref="Services.ServiceState.Faulted"/>
/// debido a una excepción no manejada en su fase de ciclo de vida.
/// Envuelve la excepción original para preservar el stack trace completo.
/// </summary>
public sealed class ServiceFaultedException : Exception
{
    public string ServiceName { get; }

    public ServiceFaultedException(string serviceName, Exception innerException)
        : base($"El servicio '{serviceName}' entró en estado Faulted: {innerException.Message}", innerException)
    {
        ServiceName = serviceName;
    }
}