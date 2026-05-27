namespace LibWpfControls.EmojiPicker;

public static class EmojiService
{
    // ── Lazy, thread-safe catalog ─────────────────────────────────────────────

    private static readonly Lazy<IReadOnlyList<EmojiItem>> _catalog =
        new(() => EmojiCatalog.All, LazyThreadSafetyMode.ExecutionAndPublication);

    private static readonly Lazy<IReadOnlyDictionary<EmojiCategory, IReadOnlyList<EmojiItem>>> _byCategory =
        new(BuildByCategory, LazyThreadSafetyMode.ExecutionAndPublication);

    // ── Prefix index: built once at first Search() call ──────────────────────
    // Dictionary<prefix, int[]> where int[] are indices into All.
    // "smil" → indices of every emoji that has a keyword starting with "smil".

    private static readonly Lazy<Dictionary<string, int[]>> _index =
        new(BuildIndex, LazyThreadSafetyMode.ExecutionAndPublication);

    // ── Public API ────────────────────────────────────────────────────────────

    private static readonly object _warmupLock = new();
    private static Task?           _warmupTask;

    /// <summary>
    /// Starts building all lazy caches on a background thread.
    /// Awaiting the returned Task guarantees the caches are ready.
    /// Safe to call multiple times — work only runs once.
    /// </summary>
    public static Task WarmupAsync()
    {
        lock (_warmupLock)
            return _warmupTask ??= Task.Run(() =>
            {
                _ = ByCategory;    // triggers _catalog + _byCategory
                _ = _index.Value;  // triggers _index (the heavy one)
            });
    }

    public static IReadOnlyList<EmojiItem> All => _catalog.Value;

    public static IReadOnlyDictionary<EmojiCategory, IReadOnlyList<EmojiItem>> ByCategory
        => _byCategory.Value;

    /// <summary>
    /// Returns emojis whose keywords start with <paramref name="query"/>.
    /// Empty/whitespace query returns <see cref="All"/>.
    /// </summary>
    public static IReadOnlyList<EmojiItem> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return All;
        var q = query.Trim().ToLowerInvariant();
        return _index.Value.TryGetValue(q, out var indices)
            ? indices.Select(i => All[i]).ToList()
            : [];
    }

    // ── Private builders ──────────────────────────────────────────────────────

    private static IReadOnlyDictionary<EmojiCategory, IReadOnlyList<EmojiItem>> BuildByCategory()
        => All.GroupBy(e => e.Category)
              .ToDictionary(g => g.Key, g => (IReadOnlyList<EmojiItem>)g.ToList());

    private static Dictionary<string, int[]> BuildIndex()
    {
        var raw = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);
        var all = All;
        for (int i = 0; i < all.Count; i++)
        {
            foreach (var keyword in all[i].Keywords)
            {
                // Insert all prefixes: "smile" → "s","sm","smi","smil","smile"
                for (int len = 1; len <= keyword.Length; len++)
                {
                    var prefix = keyword[..len];
                    if (!raw.TryGetValue(prefix, out var set))
                        raw[prefix] = set = [];
                    set.Add(i);
                }
            }
        }
        return raw.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.ToArray(),
            StringComparer.OrdinalIgnoreCase);
    }
}
