namespace LibServices.AppConfig;

/// <summary>
/// Mantiene la configuración de la app en memoria y persiste los cambios automáticamente.
///
/// Uso:
///   var service = new AppConfigService();          // carga desde disco
///   string lang  = service.Language;               // leer
///   service.SetLanguage("ES-ES");                  // cambiar y guardar
/// </summary>
public sealed class AppConfigService
{
    private readonly IAppConfigRepository _repo;
    private AppConfig _current;

    public AppConfigService() : this(new AppConfigRepository()) { }

    public AppConfigService(IAppConfigRepository repo)
    {
        _repo    = repo;
        _current = repo.Load();
    }

    public string Language => _current.Language;

    public void SetLanguage(string language)
    {
        _current.Language = language;
        _repo.Save(_current);
    }

    // ── Discord ───────────────────────────────────────────────────────────────

    public string DiscordBotToken    => _current.DiscordBotToken;
    public string DiscordGuildId     => _current.DiscordGuildId;
    public string DiscordChannelId   => _current.DiscordChannelId;
    public string DiscordGuildName   => _current.DiscordGuildName;
    public string DiscordChannelName      => _current.DiscordChannelName;
    public string DiscordInteractionMode  => _current.DiscordInteractionMode;

    public void SetDiscordConfig(
        string token, string guildId, string channelId,
        string guildName = "", string channelName = "",
        string interactionMode = "Buttons")
    {
        _current.DiscordBotToken       = token;
        _current.DiscordGuildId        = guildId;
        _current.DiscordChannelId      = channelId;
        _current.DiscordGuildName      = guildName;
        _current.DiscordChannelName    = channelName;
        _current.DiscordInteractionMode = interactionMode;
        _repo.Save(_current);
    }
}
