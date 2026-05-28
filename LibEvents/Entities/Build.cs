namespace LibEvents.Entities;

/// <summary>
/// Plantilla de equipamiento para un rol en un evento.
///
/// Reglas de slots:
///   • Todos los slots admiten máximo 1 ítem, excepto Potion y Food (hasta 10 de 1 tipo).
///   • Si MainHandItemId tiene un arma de 2 manos (IsTwoHanded=true), OffHandItemId
///     debe ser null — el arma ocupa ambas manos simultáneamente.
/// </summary>
public class Build
{
    public int     Id          { get; set; }
    public string  Name        { get; set; } = "";
    public string? Description { get; set; }

    // ── Slots de equipamiento ────────────────────────────────────────────────

    public string? HeadItemId     { get; set; }   // slottype="head"
    public string? ChestItemId    { get; set; }   // slottype="armor"
    public string? BootsItemId    { get; set; }   // slottype="shoes"
    public string? CapeItemId     { get; set; }   // slottype="cape"
    public string? BagItemId      { get; set; }   // slottype="bag"

    public string? MainHandItemId  { get; set; }  // slottype="mainhand"
    public bool    IsTwoHanded     { get; set; }  // true → OffHand bloqueado
    public string? OffHandItemId   { get; set; }  // slottype="offhand", null si 2H

    public string? PotionItemId    { get; set; }  // slottype="potion"
    public int     PotionQuantity  { get; set; } = 1;  // 1–10

    public string? FoodItemId      { get; set; }  // slottype="food"
    public int     FoodQuantity    { get; set; } = 1;  // 1–10

    public string? MountItemId     { get; set; }  // slottype="mount"

    // ── Slots adicionales (cualquier ítem, máx 1 c/u, solo visual) ───────────

    public string? Extra1ItemId    { get; set; }
    public string? Extra2ItemId    { get; set; }
    public string? Extra3ItemId    { get; set; }
    public string? Extra4ItemId    { get; set; }

    // ── Navegación ───────────────────────────────────────────────────────────

    public ICollection<BuildGroupSlot> GroupSlots { get; set; } = [];
}
