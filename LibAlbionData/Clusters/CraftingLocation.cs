namespace LibAlbionData.Clusters;

/// <summary>
/// Bonificaciones de crafting y refinado aplicables a un mapa específico.
/// Obtenidas desde craftingmodifiers.bin.
/// </summary>
public sealed record CraftingLocation
{
    /// <summary>Bonificación global de refinado (ej: 0.18 = 18%).</summary>
    public decimal RefiningBonus { get; init; }

    /// <summary>Bonificación global de crafting (ej: 0.18 = 18%).</summary>
    public decimal CraftingBonus { get; init; }

    /// <summary>
    /// Bonificaciones específicas por categoría de ítem (ej: "fiber" → 0.40, "sword" → 0.15).
    /// </summary>
    public IReadOnlyList<CraftingModifierBonus> Modifiers { get; init; } = [];
}

/// <summary>Bonificación específica de crafting para una categoría de ítem.</summary>
public sealed record CraftingModifierBonus
{
    /// <summary>Nombre de la categoría (ej: "fiber", "sword", "leather_helmet").</summary>
    public required string Name { get; init; }

    /// <summary>Valor de la bonificación (ej: 0.40 = 40%).</summary>
    public decimal Value { get; init; }
}
