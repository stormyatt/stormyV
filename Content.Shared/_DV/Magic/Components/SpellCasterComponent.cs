using Content.Shared.Alert;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._DV.Magic.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true), AutoGenerateComponentPause]
public sealed partial class SpellCasterComponent : Component
{
    //the maxium sp can go
    [DataField, AutoNetworkedField]
    public double MaxSp = 100;

    //the current sp amount
    [DataField, AutoNetworkedField]
    public double CurrentSp = 100;

    //how much soul points is gained a second. for some reasom it regains at double the value of the var.
    [DataField, AutoNetworkedField]
    public double SpRegenRate = 0.125;

    /// <summary>
    /// To avoid continuously updating our data we track the last time we updated so we can extrapolate our current soul.
    /// </summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoNetworkedField]
    [AutoPausedField]
    public TimeSpan NextUpdate = TimeSpan.Zero;

    //just a alert for soul for later use
    [DataField]
    public ProtoId<AlertPrototype> SoulAlert = "SoulEnergy";
}
