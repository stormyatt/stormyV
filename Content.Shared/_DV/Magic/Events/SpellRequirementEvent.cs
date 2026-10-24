using Content.Shared.Actions;

namespace Content.Shared._DV.Magic.Events;

[ByRefEvent]
public struct SpellRequirementEvent(double paraSpellCost, bool paraHand, EntityUid paraPerformer)
{
    /// <summary>
    /// the sp cost
    /// </summary>
    [DataField]
    public double SpellCost = paraSpellCost;

    /// <summary>
    /// if the spell requires a  
    /// </summary>
    [DataField]
    public bool SpellRequiresHands = paraHand;

    //if it passed the checks
    [DataField]
    public bool Passed = true;

    [DataField]
    public EntityUid Performer = paraPerformer;
}