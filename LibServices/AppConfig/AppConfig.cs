namespace LibServices.AppConfig;

public sealed class AppConfig
{
    public string Language { get; set; } = "EN-US";

    // ── Discord ───────────────────────────────────────────────────────────────

    /// <summary>Token del bot de Discord (se guarda en app_config.json local).</summary>
    public string DiscordBotToken  { get; set; } = "";

    /// <summary>ID del servidor Discord donde opera el bot (snowflake como string).</summary>
    public string DiscordGuildId   { get; set; } = "";

    /// <summary>ID del canal de texto donde se publican los eventos.</summary>
    public string DiscordChannelId { get; set; } = "";

    /// <summary>Nombre del servidor Discord (para mostrar en UI).</summary>
    public string DiscordGuildName { get; set; } = "";

    /// <summary>Nombre del canal Discord (para mostrar en UI).</summary>
    public string DiscordChannelName { get; set; } = "";

    /// <summary>
    /// Modo de interacción del bot Discord. Valores válidos: "Buttons" | "Reactions".
    /// </summary>
    public string DiscordInteractionMode { get; set; } = "Buttons";
}
