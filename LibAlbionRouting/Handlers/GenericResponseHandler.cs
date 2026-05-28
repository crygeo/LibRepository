using LibAlbionProtocol.Models;
using LibAlbionRouting.Dispatching;
using LibAlbionRouting.Routing;
using LibNetWork.Interfaces;

namespace LibAlbionRouting.Handlers;

public class GenericResponseHandler : PacketHandler<ResponsePacket>, IResponseDispatcher
{
    public GenericResponseRouter Router { get; } = new();

    public void Subscribe<TModel>(OperationCodes code, Action<TModel> handler)
        => Router.Subscribe(code, handler);

    protected override Task OnHandleAsync(ResponsePacket packet)
    {
        Router.TryRoute((OperationCodes)packet.OperationCode, packet.Parameters);
        return Task.CompletedTask;
    }
}
