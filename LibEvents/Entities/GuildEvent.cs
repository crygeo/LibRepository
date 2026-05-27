namespace LibEvents.Entities;

/// <summary>
/// Evento de gremio: contiene nombre, fecha, estado y opcionalmente
/// una plantilla de composición (BuildGroup) para pre-rellenar los roles.
/// </summary>
public class GuildEvent
{
    public int         Id           { get; set; }
    public string      Name         { get; set; } = "";
    public string?     Description  { get; set; }

    /// <summary>
    /// Fecha y hora programada. Null mientras el evento es plantilla (Status = Closed).
    /// Se establece al activar el evento.
    /// </summary>
    public DateTime?   ScheduledAt  { get; set; }

    /// <summary>
    /// Estado por defecto Closed = plantilla lista para activar.
    /// Al activar pasa a Open. Puede cancelarse o completarse.
    /// </summary>
    public EventStatus Status       { get; set; } = EventStatus.Draft;

    /// <summary>Composición de roles pre-definida (opcional).</summary>
    public int?        BuildGroupId { get; set; }
    public BuildGroup? BuildGroup   { get; set; }

    // ── Fase 3: Discord ──────────────────────────────────────────────────────

    /// <summary>ID del mensaje Discord con el embed del evento (null = no publicado).</summary>
    public ulong? DiscordMessageId { get; set; }

    /// <summary>ID del canal donde se publicó.</summary>
    public ulong? DiscordChannelId { get; set; }

    /// <summary>True si el evento está publicado en Discord.</summary>
    public bool IsPublished => DiscordMessageId.HasValue;

    // ── Fase 4: State Machine ────────────────────────────────────────────────

    /// <summary>
    /// Momento UTC en que empezó el período Running actual.
    /// Null cuando no está en Running (Draft, Preparation, Paused, Finished, Closed, Cancelled).
    /// </summary>
    public DateTime? InProgressStartedAt { get; set; }

    /// <summary>
    /// Tiempo acumulado antes de la última pausa.
    /// TotalElapsed = ElapsedBeforePause + (UtcNow - InProgressStartedAt) [si Running]
    ///              = ElapsedBeforePause                                   [si Paused/Finished/Closed]
    /// </summary>
    public TimeSpan ElapsedBeforePause { get; set; } = TimeSpan.Zero;

    /// <summary>Estado en el que estaba el evento al ser cancelado. Null si no es Cancelled.</summary>
    public EventStatus? CancelledFromStatus { get; set; }

    /// <summary>
    /// Tiempo transcurrido del cronómetro en el momento de la cancelación.
    /// Null si el evento fue cancelado antes de entrar a Running.
    /// </summary>
    public TimeSpan? CancelledElapsedTime { get; set; }

    /// <summary>Participantes inscritos vía reacciones Discord.</summary>
    public ICollection<EventParticipant> Participants { get; set; } = [];
}
