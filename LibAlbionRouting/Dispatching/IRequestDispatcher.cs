using LibAlbionProtocol.Models;
using LibNetWork.Interfaces;

namespace LibAlbionRouting.Dispatching;

/// <summary>
/// Despachador de requests de red de Albion.
/// Espejo de <see cref="IEventDispatcher"/> para <see cref="RequestPacket"/>.
/// </summary>
public interface IRequestDispatcher : IPacketHandler
{
    void Subscribe<TModel>(OperationCodes code, Action<TModel> handler);
}
