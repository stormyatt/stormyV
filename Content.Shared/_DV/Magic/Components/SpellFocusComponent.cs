using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Content.Shared._DV.Magic.Systems;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;
namespace Content.Shared._DV.Magic.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, Access(typeof(SharedSpellCasterSystem))]
public sealed partial class SpellFocusComponent : Component
{
    //wether the focus has a spell
    [DataField, AutoNetworkedField]
    public bool hasSpell = false;

    //how much to recharge each time you charge it
    [DataField, AutoNetworkedField]
    public float rechargeTime = 1f;

    //how many charges are restored per instance
    [DataField, AutoNetworkedField]
    public int rechargeAmount = 1;

    /// the sp cost if it has a spell it uses
    [DataField, AutoNetworkedField]
    public double spellSpCost = 0.0;
}
