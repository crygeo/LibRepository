namespace LibServiceLifecycle;


/// <summary>Argumento del evento <see cref="IService.StateChanged"/>.</summary>
public sealed class ServiceStateChangedArgs(ServiceState previous, ServiceState current) : EventArgs
{
    public ServiceState Previous { get; } = previous;
    public ServiceState Current  { get; } = current;
}