using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Content.Shared.Item;
using Content.Shared._DV.Magic.Systems;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;
namespace Content.Shared._DV.Magic.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class DisguisableFocusComponent : Component
{
    /// <summary>
    /// To avoid continuously updating our data we track the last time we updated so we can extrapolate our current soul.
    /// </summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoNetworkedField]
    [AutoPausedField]
    public TimeSpan NextUpdate = TimeSpan.Zero;

    //whether its disquised
    [DataField, AutoNetworkedField]
    public bool disguised = false;

    //what comp to give 
    [DataField]
    public ComponentRegistry Components = new();

    //what visuals for disuise
    [DataField]
    public ItemComponent DisguisedItemComp = new();

    //whatvisuals to return to
    [DataField]
    public ItemComponent UnDisguisedItemComp = new();

    //this is all bad, i hate this a lot
    //what name 
    [DataField, AutoNetworkedField]
    public string DisguisedName = "uh oh disguised";

    //what desc 
    [DataField, AutoNetworkedField]
    public string DisguisedDescription = "uh oh disguised";

    //what name to return to 
    [DataField, AutoNetworkedField]
    public string UnDisguisedName = "uh oh! un disguised";

    //what desc to return to
    [DataField, AutoNetworkedField]
    public string UnDisguisedDescription = "uh oh! un disguised";
}
