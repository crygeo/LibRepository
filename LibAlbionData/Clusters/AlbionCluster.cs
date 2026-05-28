namespace LibAlbionData.Clusters;

/// <summary>
/// Representa un mapa (cluster) del mundo de Albion Online.
///
/// Propiedades de localización del biome:
///   <see cref="Biome"/>, <see cref="Continent"/> y <see cref="ClusterQuality"/>
///   solo tienen valor para zonas de Outlands (rareresourcedistribution = OUT_Qx).
///   Las ciudades (DEFAULT) y otras zonas sin bonificaciones de grupo las dejan en null.
/// </summary>
public sealed record AlbionCluster
{
    public required string ClusterId { get; init; }
    public required string DisplayName { get; init; }
    public required string RareResourceDistribution { get; init; }

    /// <summary>
    /// Tipo de zona tal como figura en world.xml (ej: "PLAYERCITY_SAFEAREA_01", "TUNNEL_HIDEOUT").
    /// Útil para filtrar la lista de ciudades en la UI.
    /// </summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>
    /// Biome del mapa: FOREST, SWAMP, STEPPE, MOUNTAIN o HIGHLAND.
    /// Null para ciudades y zonas sin grupo de crafting.
    /// </summary>
    public string? Biome { get; init; }

    /// <summary>
    /// Continente: actualmente solo "OUTLANDS".
    /// Null para zonas que no tienen modificadores de grupo.
    /// </summary>
    public string? Continent { get; init; }

    /// <summary>
    /// Calidad de la zona: Q1..Q6.
    /// Null para zonas que no tienen modificadores de grupo.
    /// </summary>
    public string? ClusterQuality { get; init; }
}
