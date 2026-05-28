using LibAlbionProtocol.Parsing;

namespace LibAlbionProtocol.PacketModels;

/// <summary>
/// Modelo del evento <b>FullAchievementInfo</b> (código 151).
///
/// Se dispara cuando el jugador cambia de mapa o inicia sesión.
/// Key 2, 3, 4 y 5 son arrays paralelos: <c>Key3[i]</c>, <c>Key4[i]</c> y
/// <c>Key5[i]</c> describen el achievement <c>Key2[i]</c>.
/// </summary>
public class FullAchievementInfoModel : ModelHandler
{
    // ── Keys del evento ──────────────────────────────────────────────────────

    /// <summary>
    /// Key 0 — valor observado cambiando entre mapas. Significado exacto pendiente.
    /// </summary>
    [Parse(0)]
    public long ContextId { get; private set; }

    /// <summary>
    /// Key 1 — IDs de achievements que están al nivel máximo.
    /// Es un subconjunto de Key 2: los achievements aquí presentes tienen
    /// <see cref="PlayerAchievementEntry.IsAtMaxLevel"/> = true.
    /// </summary>
    [Parse(1, typeof(ShortArrayConverter))]
    public short[]? LevelsMax { get; private set; }

    /// <summary>
    /// Key 2 — IDs ordinales de achievements. Corre paralelo con Key 3, 4 y 5.
    /// </summary>
    [Parse(2, typeof(ShortArrayConverter))]
    public short[]? AchievementOrdinalIds { get; private set; }

    /// <summary>Key 3 — Niveles (0–100+) paralelos a Key 2.</summary>
    [Parse(3, typeof(ByteArrayConverter))]
    public byte[]? Levels { get; private set; }

    /// <summary>Key 4 — Aprendizaje rapido activado, paralelo a Key 2.</summary>
    [Parse(4, typeof(BoolArrayConverter))]
    public bool[]? LearningPointsEnabledFlags { get; private set; }

    /// <summary>Key 5 — Seguir activado, paralelo a Key 2.</summary>
    [Parse(5, typeof(BoolArrayConverter))]
    public bool[]? TrackingEnabledFlags { get; private set; }

    public PlayerAchievementEntry[] AchievementIds { get; private set; } = [];

    // ── Constructor ──────────────────────────────────────────────────────────

    public FullAchievementInfoModel(Dictionary<byte, object> parameters)
        : base(parameters)
    {
        // En este punto [Parse] ya ejecutó para todos los keys.
        // Completar cada entrada con los datos de los otros arrays.
        CompleteEntries();
    }

    // ── Combinación de keys ──────────────────────────────────────────────────


    private void CompleteEntries()
    {
        var ids     = AchievementOrdinalIds ?? [];
        var maxIds  = LevelsMax             ?? [];

        WarnIfMismatched(nameof(Levels),                    Levels?.Length,                    ids.Length);
        WarnIfMismatched(nameof(LearningPointsEnabledFlags), LearningPointsEnabledFlags?.Length, ids.Length);
        WarnIfMismatched(nameof(TrackingEnabledFlags),       TrackingEnabledFlags?.Length,        ids.Length);

        var entries    = new PlayerAchievementEntry[ids.Length];
        for (var i = 0; i < ids.Length; i++)
        {
            entries[i] = new PlayerAchievementEntry
            {
                Index                 = i,
                Id                    = ids[i],
                Level                 = GetOrDefault(Levels, i),
                LearningPointsEnabled = GetOrDefault(LearningPointsEnabledFlags, i),
                TrackingEnabled       = GetOrDefault(TrackingEnabledFlags, i),
            };
        }

        var maxEntries = new PlayerAchievementEntry[maxIds.Length];
        for (var i = 0; i < maxIds.Length; i++)
        {
            maxEntries[i] = new PlayerAchievementEntry
            {
                Index        = i,
                Id           = maxIds[i],
                IsAtMaxLevel = true,
            };
        }

        AchievementIds = [..entries, ..maxEntries];
    }

    private static byte GetOrDefault(byte[]? values, int index)
        => values is not null && index < values.Length ? values[index] : (byte)0;

    private static bool GetOrDefault(bool[]? values, int index)
        => values is not null && index < values.Length && values[index];

    private static void WarnIfMismatched(string name, int? actualLength, int expectedLength)
    {
        if (actualLength == expectedLength) return;

        System.Diagnostics.Debug.WriteLine(
            $"[FullAchievementInfoModel] {name} length mismatch. " +
            $"Expected {expectedLength}, got {actualLength?.ToString() ?? "null"}.");
    }

    // ── Helpers de consulta ──────────────────────────────────────────────────

    /// <summary>Todas las entradas, incluidas las de nivel 0.</summary>
    public IEnumerable<PlayerAchievementEntry> GetAllEntries()
        => AchievementIds ?? [];

    /// <summary>Solo entradas con nivel > 0 (specs activos del jugador).</summary>
    public IEnumerable<PlayerAchievementEntry> GetActiveEntries()
        => GetAllEntries().Where(e => e.Level > 0);
}
