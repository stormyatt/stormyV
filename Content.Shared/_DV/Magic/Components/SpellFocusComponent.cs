using Robust.Shared.Prototypes;
namespace Content.Shared._DV.Magic.Components;

[RegisterComponent]
public sealed partial class SpellFocusComponent : Component
{
    //wether the focus is disguised as a diffrent item.
    bool isHidden = false;
}
