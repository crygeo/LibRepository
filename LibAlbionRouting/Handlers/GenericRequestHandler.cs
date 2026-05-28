using LibAlbionProtocol.Models;
using LibAlbionRouting.Dispatching;
using LibAlbionRouting.Routing;
using LibNetWork.Interfaces;

namespace LibAlbionRouting.Handlers;

public class GenericRequestHandler : PacketHandler<RequestPacket>, IRequestDispatcher
{
    public GenericRequestRouter Router { get; } = new();

    public void Subscribe<TModel>(OperationCodes code, Action<TModel> handler)
        => Router.Subscribe(code, handler);

    protected override Task OnHandleAsync(RequestPacket packet)
    {
        Router.TryRoute((OperationCodes)packet.OperationCode, packet.Parameters);
        return Task.CompletedTask;
    }
}
