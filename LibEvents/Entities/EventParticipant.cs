namespace LibEvents.Entities;

/// <summary>
/// Registro de un miembro del gremio que se inscribe en un evento
/// reaccionando al mensaje de Discord con el emoji de su build.
/// </summary>
public class EventParticipant
{
    public int    Id              { get; set; }
    public int    EventId         { get; set; }

    /// <summary>ID de usuario Discord (snowflake).</summary>
    public ulong  DiscordUserId   { get; set; }

    /// <summary>Nombre de usuario global Discord en el momento de inscripción (p.ej. "johndoe").</summary>
    public string DiscordUsername { get; set; } = "";

    /// <summary>
    /// Apodo del servidor (nickname) en el momento de inscripción.
    /// Null si el usuario no tiene apodo configurado en ese servidor.
    /// Guardado para historial: permite rastrear cambios de nombre.
    /// </summary>
    public string? DiscordNickname { get; set; }

    /// <summary>Build con el que se inscribió (null = interés genérico).</summary>
    public int?   BuildId         { get; set; }

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    // ── Navegación ───────────────────────────────────────────────────────────
    public GuildEvent? Event { get; set; }
    public Build?      Build { get; set; }
}
