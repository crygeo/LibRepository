using LibAlbionRouting.Dispatching;

namespace LibAlbionRouting.Handlers;

/// <summary>
/// Contrato para handlers de eventos de red de Albion.
///
/// Cada handler encapsula la lógica de uno o varios eventos relacionados
/// (un concern). El registro es explícito: crear la instancia no provoca
/// efectos secundarios; solo <see cref="Register"/> suscribe los callbacks.
/// </summary>
public interface IEventHandler
{
    void Register(IEventDispatcher dispatcher);
}
