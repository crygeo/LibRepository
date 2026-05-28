using LibAlbionRouting.Dispatching;

namespace LibAlbionRouting.Handlers;

/// <summary>
/// Registrador centralizado de handlers de requests.
/// Uso fluente, igual que <see cref="EventHandlerRegistry"/>:
///
/// <code>
/// new RequestHandlerRegistry()
///     .Add(new SomeRequestHandler(...))
///     .RegisterAll(requestDispatcher);
/// </code>
/// </summary>
public sealed class RequestHandlerRegistry
{
    private readonly List<IRequestHandler> _handlers = [];

    public RequestHandlerRegistry Add(IRequestHandler handler)
    {
        _handlers.Add(handler);
        return this;
    }

    public void RegisterAll(IRequestDispatcher dispatcher)
    {
        foreach (var handler in _handlers)
            handler.Register(dispatcher);
    }
}
