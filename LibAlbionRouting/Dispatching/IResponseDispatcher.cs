using LibAlbionProtocol.Models;
using LibNetWork.Interfaces;

namespace LibAlbionRouting.Dispatching;

/// <summary>
/// Despachador de respuestas de red de Albion.
/// Espejo de <see cref="IEventDispatcher"/> para <see cref="ResponsePacket"/>.
/// </summary>
public interface IResponseDispatcher : IPacketHandler
{
    void Subscribe<TModel>(OperationCodes code, Action<TModel> handler);
}
