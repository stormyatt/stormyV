using System.Linq;
using Content.Shared.Actions;
using Content.Shared.Administration.Logs;
using Content.Shared.Alert;
using Content.Shared.Database;
using Content.Shared.Physics;
using Content.Shared.Magic;
using Content.Shared._DV.Magic.Events;
using Content.Shared._DV.Magic.Components;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Popups;
using Content.Shared.RepulseAttract;
using Content.Shared.Rounding;
using Content.Shared.Rejuvenate;
using Robust.Shared.Timing;

namespace Content.Shared._DV.Magic.Systems;

public abstract class SharedSpellCasterSystem : EntitySystem
{
    [Dependency] private readonly ISharedAdminLogManager _adminLogger = default!;
    [Dependency] private readonly AlertsSystem _alerts = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedMagicSystem  _oldMagic = default!;
    [Dependency] private readonly RepulseAttractSystem _repulse = default!;
    [Dependency] protected readonly IGameTiming Timing = default!;
    [Dependency] private readonly SharedTransformSystem _xForm = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SpellCasterComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<SpellCasterComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<SpellCasterComponent, RejuvenateEvent>(OnRejuvenate);

        SubscribeLocalEvent<ArcaneKnockSpellEvent>(OnArcaneKnockSpell);
        SubscribeLocalEvent<RepulseAttractComponent, RepulseSpellEvent>(OnRepulseSpell);
    }

    protected virtual void OnShutdown(Entity<SpellCasterComponent> entity, ref ComponentShutdown args)
    {
        _alerts.ClearAlert(entity.Owner, entity.Comp.SoulAlert);
    }

    private void OnStartup(Entity<SpellCasterComponent> entity, ref ComponentStartup args)
    {
        SetSoulAlert(entity, entity.Comp);
    }

    private void OnRejuvenate(Entity<SpellCasterComponent> entity, ref RejuvenateEvent args)
    {
        entity.Comp.CurrentSp = entity.Comp.MaxSp;
        SetSoulAlert(entity, entity.Comp);
        Dirty(entity);
    }

    //updates soul alert
    private void SetSoulAlert(EntityUid uid, SpellCasterComponent? component = null)
    {
        if (component == null || component.Deleted)
            return;
        var severity = ContentHelpers.RoundToLevels(component.CurrentSp, component.MaxSp, 11);
        _alerts.ShowAlert(uid, component.SoulAlert, (short) severity);
    }

    //both modifes soul and checks if the spell can be cast
    public bool TryConsumeSoul(EntityUid uid, double value, SpellCasterComponent? component = null)
    {
        if (!Resolve(uid, ref component, false))
        {
            return false;
        }

        //checking if theres even enough sp
        if((component.CurrentSp - value) < 0)
        {
            return false;
        }

        component.CurrentSp -= value;

        SetSoulAlert(uid, component);
        Dirty(uid, component);
        return true;
    }

    //check if you have a focus in hand
    public bool BeforeCastFocusCheck(EntityUid uid)
    {
        var FocusQuery = GetEntityQuery<SpellFocusComponent>();
        IEnumerable<EntityUid> handItems = _hands.EnumerateHeld(uid);
        foreach (var heldItem in handItems)
        {
            if(FocusQuery.TryGetComponent(heldItem, out var comp))
            {
                return true;
            }
        }
        return false;
    }

    //checks all the requirments. 
    //parameters: uid = uid of caster, spellcost = spell sp to reduce, requiresOpenHand = if it needs a free hand to cast
    public bool BeforeCastRequirmentCheck(EntityUid uid, double spCost = 0.0, bool requiresOpenHand = false)
    {
        var soulQuery = GetEntityQuery<SpellCasterComponent>();
        //check if the person even can cast spells first
        if(!soulQuery.TryGetComponent(uid, out var spellCastComp))
        {
            _popup.PopupEntity(Loc.GetString("spellcaster-no-comp"), uid, uid);
            return false;
        }
        //check if they actual have hands 
        var handsQuery = GetEntityQuery<HandsComponent>();
        if (!handsQuery.TryGetComponent(uid, out var handsComp))
        {
            _popup.PopupEntity(Loc.GetString("spellcaster-no-hand"), uid, uid);
            return false;
        }
        //check if you have a spellfocus
        if (!BeforeCastFocusCheck(uid))
        {
            _popup.PopupEntity(Loc.GetString("spellcaster-no-focus"), uid, uid);
            return false;
        }
        //check for open hand if you need to
        if (requiresOpenHand)
        {
            if (!_hands.TryGetEmptyHand((uid, handsComp), out var pointlessHand)) //a hand because we need one for the function to work 
            {
                _popup.PopupEntity(Loc.GetString("spellcaster-no-open-hand"), uid, uid);
                return false;
            }
        }
        
        //this has to be last or we'll lower sp without doing the spell
        if(!TryConsumeSoul(uid, spCost, spellCastComp))
        {
            _popup.PopupEntity(Loc.GetString("spellcaster-no-sp"), uid, uid);
            return false;
        }
        return true;
    }

    //regens all souls
    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        //get everyspellcaster component
        var soulQuery = GetEntityQuery<SpellCasterComponent>();
        var Query = EntityQueryEnumerator<SpellCasterComponent>();
        var curTime = Timing.CurTime;

        while (Query.MoveNext(out var uid, out _))
        {
            // making sure there is a component and its time to update it
            if (!soulQuery.TryGetComponent(uid, out var comp))
            {
                continue;
            }
            //making sure we dont do this every frame
            if (comp.NextUpdate > curTime)
            {
                continue;
            }
            comp.NextUpdate += TimeSpan.FromSeconds(1f);

            //regen each soul amount. check if it goes over max
            if (comp.MaxSp < (comp.CurrentSp += comp.SpRegenRate))
            {
                comp.CurrentSp = comp.MaxSp;
            } else 
            {
                comp.CurrentSp += comp.SpRegenRate;
            }
            
            SetSoulAlert(uid, comp);
            Dirty(uid, comp);
        }
    }

    //event list

    private void OnArcaneKnockSpell(ArcaneKnockSpellEvent args)
    {
        if (args.Handled || !BeforeCastRequirmentCheck(args.Performer, 25.0, false))
        {
            args.Handled = true;
            return;
        }
        _oldMagic.Knock(args.Performer, args.Range);
        args.Handled = true;
    }

    private void OnRepulseSpell(Entity<RepulseAttractComponent> ent, ref RepulseSpellEvent args)
    {
        if (args.Handled || !BeforeCastRequirmentCheck(args.Performer, 10.0, false))
        {
            args.Handled = true;
            return;
        }

        var position = _xForm.GetMapCoordinates(args.Performer);
        args.Handled = _repulse.TryRepulseAttract(position, args.Performer, ent.Comp.Speed, ent.Comp.Range, ent.Comp.Whitelist, ent.Comp.CollisionMask);
    }
}