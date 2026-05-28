using LibAlbionProtocol.Parsing;

namespace LibAlbionProtocol.PacketModels;

/// <summary>
/// Modelo del response <b>Join</b> (código 2).
///
/// Se dispara cuando el jugador inicia sesión o cambia de mapa.
/// Key 2 — nombre del jugador.
/// Key 58 — nombre del gremio (vacío si no pertenece a ninguno).
/// </summary>
public class JoinModel : ModelHandler
{
    // ── Keys del response ────────────────────────────────────────────────────

    /// <summary>Key 2 — nombre del jugador.</summary>
    [Parse(2)]
    public string PlayerName { get; private set; } = "";

    /// <summary>Key 58 — nombre del gremio; vacío si el jugador no tiene gremio.</summary>
    [Parse(58)]
    public string GuildName { get; private set; } = "";

    // ── Constructor ──────────────────────────────────────────────────────────

    public JoinModel(Dictionary<byte, object> parameters) : base(parameters) { }
}
