using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Content.Shared._DV.Magic.Systems;
namespace Content.Shared._DV.Magic.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, Access(typeof(SharedSpellCasterSystem))]
public sealed partial class SpellSigilComponent : Component
{
    /// <summary>
    /// the sp cost
    /// </summary>
    [DataField, AutoNetworkedField]
    public double spellSpCost = 0.0;

    /// <summary>
    /// if the spell requires an open hand. this needs to false to work
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool spellRequireOpenHand = false;
}
