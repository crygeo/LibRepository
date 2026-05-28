using LibAlbionRouting.Dispatching;

namespace LibAlbionRouting.Handlers;

/// <summary>
/// Registrador centralizado de handlers de eventos.
///
/// Agrupa todos los <see cref="IEventHandler"/> del sistema y los registra
/// en un solo punto de llamada. Uso fluente: encadenar <see cref="Add"/>
/// y llamar <see cref="RegisterAll"/> una sola vez en el startup.
///
/// <code>
/// new EventHandlerRegistry()
///     .Add(new AchievementHandler(...))
///     .Add(new CharacterStatsHandler(...))
///     .RegisterAll(eventDispatcher);
/// </code>
/// </summary>
public sealed class EventHandlerRegistry
{
    private readonly List<IEventHandler> _handlers = [];

    public EventHandlerRegistry Add(IEventHandler handler)
    {
        _handlers.Add(handler);
        return this;
    }

    public void RegisterAll(IEventDispatcher dispatcher)
    {
        foreach (var handler in _handlers)
            handler.Register(dispatcher);
    }
}
