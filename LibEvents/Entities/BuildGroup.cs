namespace LibEvents.Entities;

/// <summary>
/// Colección de roles (builds) preconfigurada para crear eventos rápidamente.
/// Ejemplo: "AVA x10" → 1×Offtank, 1×Healer, 2×Falce, 1×Frost…
/// </summary>
public class BuildGroup
{
    public int    Id   { get; set; }
    public string Name { get; set; } = "";

    public ICollection<BuildGroupSlot> Slots { get; set; } = [];
}
