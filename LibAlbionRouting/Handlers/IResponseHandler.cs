using LibAlbionRouting.Dispatching;

namespace LibAlbionRouting.Handlers;

/// <summary>
/// Contrato para handlers de respuestas de red de Albion.
/// Espejo de <see cref="IEventHandler"/> para <see cref="IResponseDispatcher"/>.
/// </summary>
public interface IResponseHandler
{
    void Register(IResponseDispatcher dispatcher);
}
