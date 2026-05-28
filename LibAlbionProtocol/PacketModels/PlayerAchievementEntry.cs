namespace LibAlbionProtocol.PacketModels;

/// <summary>
/// Entrada individual del evento <b>FullAchievementInfo</b> (código 151).
///
/// Combina los keys paralelos del evento en un objeto único:
/// <list type="table">
///   <item><term>Key 2 → <see cref="Id"/></term><description>OrdinalId del achievement.</description></item>
///   <item><term>Key 3 → <see cref="Level"/></term><description>Nivel actual (0–100+).</description></item>
///   <item><term>Key 4 → <see cref="LearningPointsEnabled"/></term><description>Aprendizaje rapido activado.</description></item>
///   <item><term>Key 5 → <see cref="TrackingEnabled"/></term><description>Seguir activado.</description></item>
/// </list>
///
/// Se guarda tal cual llega — sin transformación.
/// Para resolver el nombre: <c>IAchievementDataService.ByOrdinal[entry.Id]</c>.
/// </summary>
public sealed record PlayerAchievementEntry
{
    /// <summary>Posición del elemento dentro del array Key 2 del evento.</summary>
    public int Index { get; init; }

    /// <summary>
    /// OrdinalId del achievement (clave numérica del servidor).
    /// Usar como índice en <c>IAchievementDataService.ByOrdinal</c>.
    /// </summary>
    public int Id { get; init; }

    /// <summary>Nivel actual del jugador (puede superar 100).</summary>
    public int Level { get; init; }

    /// <summary>
    /// True si el servidor reportó este achievement en Key 1 (UnknownKey1),
    /// indicando que está al nivel máximo (100 base ó 120 para armas).
    /// Cuando es true, <see cref="Level"/> puede no reflejar el máximo real —
    /// el use case debe resolverlo contra <c>AlbionAchievement.MaxLevel</c>.
    /// </summary>
    public bool IsAtMaxLevel { get; init; }

    /// <summary>True si el aprendizaje rapido esta activado para este achievement.</summary>
    public bool LearningPointsEnabled { get; init; }

    /// <summary>True si "Seguir" esta activado para este achievement.</summary>
    public bool TrackingEnabled { get; init; }

    /// <summary>Compatibilidad temporal: usar <see cref="LearningPointsEnabled"/>.</summary>
    [Obsolete("Use LearningPointsEnabled.")]
    public bool K4 => LearningPointsEnabled;

    /// <summary>Compatibilidad temporal: usar <see cref="TrackingEnabled"/>.</summary>
    [Obsolete("Use TrackingEnabled.")]
    public bool K5 => TrackingEnabled;
}
