using LibAlbionRouting.Dispatching;

namespace LibAlbionRouting.Handlers;

/// <summary>
/// Contrato para handlers de requests de red de Albion.
/// Espejo de <see cref="IEventHandler"/> para <see cref="IRequestDispatcher"/>.
/// </summary>
public interface IRequestHandler
{
    void Register(IRequestDispatcher dispatcher);
}
