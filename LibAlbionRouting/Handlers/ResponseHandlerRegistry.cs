using LibAlbionRouting.Dispatching;

namespace LibAlbionRouting.Handlers;

/// <summary>
/// Registrador centralizado de handlers de respuestas.
/// Uso fluente, igual que <see cref="EventHandlerRegistry"/>:
///
/// <code>
/// new ResponseHandlerRegistry()
///     .Add(new JoinHandler(...))
///     .RegisterAll(responseDispatcher);
/// </code>
/// </summary>
public sealed class ResponseHandlerRegistry
{
    private readonly List<IResponseHandler> _handlers = [];

    public ResponseHandlerRegistry Add(IResponseHandler handler)
    {
        _handlers.Add(handler);
        return this;
    }

    public void RegisterAll(IResponseDispatcher dispatcher)
    {
        foreach (var handler in _handlers)
            handler.Register(dispatcher);
    }
}
