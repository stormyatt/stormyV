using Robust.Shared.Prototypes;
namespace Content.Shared._DV.Magic.Components;

[RegisterComponent]
public sealed partial class SpellCastingComponent : Component
{
    [DataField]
    public double MaxSp = 100;

    [DataField]
    public double CurrentSp = 100;

    [DataField]
    public double SpRegen = 0.25;
}
