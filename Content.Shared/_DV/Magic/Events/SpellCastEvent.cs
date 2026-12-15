using Content.Shared.Actions;

namespace Content.Shared._DV.Magic.Events;

public abstract partial class SpellCastEvent : InstantActionEvent
{
    /// <summary>
    /// the sp cost
    /// </summary>
    [DataField]
    public double spellSpCost = 0.0;

    /// <summary>
    /// if the spell requires an open hand
    /// </summary>
    [DataField]
    public bool spellRequireOpenHand = false;
}