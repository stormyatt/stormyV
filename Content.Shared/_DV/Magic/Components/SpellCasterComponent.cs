using Robust.Shared.Prototypes;
namespace Content.Shared._DV.Magic.Components;

[RegisterComponent]
public sealed partial class SpellCasterComponent : Component
{
    [DataField]
    public double MaxSp = 100;

    [DataField]
    public double CurrentSp = 100;

    [DataField]
    public double SpRegenRate = 0.25;
}
