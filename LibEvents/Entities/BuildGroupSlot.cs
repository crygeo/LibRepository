namespace LibEvents.Entities;

/// <summary>
/// Fila de la tabla pivote BuildGroup ↔ Build.
/// Quantity permite repetir el mismo rol (ej. 2× Falce en el mismo grupo).
/// SortOrder controla el orden de aparición en la lista de slots del evento.
/// </summary>
public class BuildGroupSlot
{
    public int     Id           { get; set; }
    public int     BuildGroupId { get; set; }
    public int     BuildId      { get; set; }
    public int     Quantity     { get; set; } = 1;
    public int     SortOrder    { get; set; }
    /// <summary>Emoji asignado a este slot en este grupo (independiente del Build).</summary>
    public string? Emoji        { get; set; }

    public BuildGroup BuildGroup { get; set; } = null!;
    public Build      Build      { get; set; } = null!;
}
