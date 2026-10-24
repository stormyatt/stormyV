using Robust.Shared.Prototypes;
namespace Content.Shared._DV.Magic.Components;

[RegisterComponent]
public sealed partial class ArcaneKnockSpellComponent : Component
{
    /// <summary>
    /// The range this spell opens doors in
    /// 10f is the default
    /// Should be able to open all doors/lockers in visible sight
    /// </summary>
    [DataField]
    public float Range = 10f;
}
