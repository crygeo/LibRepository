namespace LibEvents.Discord;

/// <summary>
/// Controla cómo los usuarios se inscriben a eventos de Discord.
/// </summary>
public enum DiscordInteractionMode
{
    /// <summary>Botones de componente de mensaje (por defecto). Sin reacciones de emoji.</summary>
    Buttons,

    /// <summary>Reacciones de emoji. Sin botones.</summary>
    Reactions,
}
