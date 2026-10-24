using System.Linq;
using Content.Shared.Magic;
using Content.Shared._DV.Magic.Components;
using Content.Shared._DV.Magic.Events;
using Content.Shared.Popups;


namespace Content.Shared._DV.Magic.Systems;

public abstract class SharedSpellEventSystem : EntitySystem
{
    [Dependency] private readonly SharedSpellCasterSystem _spellCaster = default!;
    [Dependency] private readonly SharedMagicSystem  _oldMagic = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ArcaneKnockSpellEvent>(OnArcaneKnockSpell);
    }

    private void OnArcaneKnockSpell(ArcaneKnockSpellEvent args)
    {
        _popup.PopupEntity(Loc.GetString("spellcaster-no-comp"), args.Performer, PopupType.Medium);
        if (args.Handled || _spellCaster.BeforeCastRequirmentCheck(args.Performer, 25.0, false))
            return;

        _oldMagic.Knock(args.Performer, args.Range);
        args.Handled = true;
    }
}