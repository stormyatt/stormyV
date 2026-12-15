using System.Linq;
using Content.Shared.Actions;
using Content.Shared.Administration.Logs;
using Content.Shared.Alert;
using Content.Shared.Database;
using Content.Shared.DoAfter;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Item;
using Content.Shared.Physics;
using Content.Shared.Magic;
using Content.Shared._DV.Magic.Events;
using Content.Shared._DV.Magic.Components;
using Content.Shared.Popups;
using Content.Shared.RepulseAttract;
using Content.Shared.Rounding;
using Content.Shared.Rejuvenate;
using Robust.Shared.Timing;
using Content.Shared.Timing;
using Content.Shared.Verbs;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;



namespace Content.Shared._DV.Magic.Systems;

public abstract class SharedSpellCasterSystem : EntitySystem
{
    [Dependency] private readonly ISharedAdminLogManager _adminLogger = default!;
    [Dependency] private readonly AlertsSystem _alerts = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfterSystem = default!;
    [Dependency] private readonly IEntityManager _entities = default!;
    [Dependency] private readonly SharedGunSystem _gunSystem = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly SharedItemSystem _itemSystem = default!;
    [Dependency] private readonly MetaDataSystem _metaData = default!;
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

        SubscribeLocalEvent<SpellSigilComponent, ShotAttemptedEvent>(OnSigilShoot);
        SubscribeLocalEvent<SpellFocusComponent, ShotAttemptedEvent>(OnFocusShoot);
        SubscribeLocalEvent<SpellFocusComponent, SpellRechargeDoAfterEvent>(Recharge);
        SubscribeLocalEvent<SpellFocusComponent, GetVerbsEvent<InteractionVerb>>(AddRechargeVerb);
        
        SubscribeLocalEvent<DisguiseFocusEvent>(OnDisguisableFocusToggle);
        SubscribeLocalEvent<ArcaneKnockSpellEvent>(OnArcaneKnockSpell);
        SubscribeLocalEvent<RepulseAttractComponent, RepulseAttractSpellEvent>(OnRepulseAttractSpell);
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
    public bool BeforeCastRequirmentCheck(EntityUid uid, double spCost = 0.0)
    {
        //check if the person even can cast spells first
        var soulQuery = GetEntityQuery<SpellCasterComponent>();
        if(!soulQuery.TryGetComponent(uid, out var spellCastComp))
        {
            _popup.PopupClient(Loc.GetString("spellcaster-no-comp"), uid, uid);
            return false;
        }
        //check if they actual have hands 
        var handsQuery = GetEntityQuery<HandsComponent>();
        if (!handsQuery.TryGetComponent(uid, out var handsComp))
        {
            _popup.PopupClient(Loc.GetString("spellcaster-no-hand"), uid, uid);
            return false;
        }
        //check if you have a spellfocus
        if (!BeforeCastFocusCheck(uid))
        {
            _popup.PopupClient(Loc.GetString("spellcaster-no-focus"), uid, uid);
            return false;
        }
        
        //this has to be last or we'll lower sp without doing the spell
        if(!TryConsumeSoul(uid, spCost, spellCastComp))
        {
            _popup.PopupClient(Loc.GetString("spellcaster-no-sp"), uid, uid);
            return false;
        }
        return true;
    }

    //generic event list

    private void OnSigilShoot(Entity<SpellSigilComponent> ent, ref ShotAttemptedEvent args)
    {
        if (!BeforeCastRequirmentCheck(args.User, ent.Comp.spellSpCost))
        {
            args.Cancel();
            return;
        }
    }

    private void OnFocusShoot(Entity<SpellFocusComponent> ent, ref ShotAttemptedEvent args)
    {
        //we just do the spellcaster check cause wands should have seperate sp removale
        var soulQuery = GetEntityQuery<SpellCasterComponent>();
        if (!soulQuery.TryGetComponent(args.User, out var spellCastComp))
        {
            _popup.PopupClient(Loc.GetString("spellcaster-no-comp"), args.User, args.User);
            args.Cancel();
            return;
        }
    }

    private void Recharge(Entity<SpellFocusComponent> ent, ref SpellRechargeDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled)
            return;

        if (TryComp<BasicEntityAmmoProviderComponent>(ent.Owner, out var basicAmmoComp) && basicAmmoComp.Count != null && basicAmmoComp.Capacity != null)
        {
            //i could not tell you why its like this
            if (basicAmmoComp.Count.Value + ent.Comp.rechargeAmount > basicAmmoComp.Capacity.Value)
            {
                return;
            }

            if (!BeforeCastRequirmentCheck(args.User, ent.Comp.spellSpCost))
                return;

            if(_gunSystem.UpdateBasicEntityAmmoCount((ent.Owner, basicAmmoComp), basicAmmoComp.Count.Value + ent.Comp.rechargeAmount))
            {
                args.Repeat = true;
            }
        }
    }

    //parameters: item = uid of the item, spellfocus = spellfocus, user = the uid of the user
    private void TryRecharge(EntityUid item, SpellFocusComponent component, EntityUid user)
    {
        //we just do the spellcaster check these so they dont waste time
        var soulQuery = GetEntityQuery<SpellCasterComponent>();
        if (!soulQuery.TryGetComponent(user, out var spellCastComp))
        {
            _popup.PopupClient(Loc.GetString("spellcaster-no-comp"), user, user);
            return;
        }

        if (spellCastComp.CurrentSp < component.spellSpCost)
        {
            _popup.PopupClient(Loc.GetString("spellcaster-no-sp"), user, user);
            return;
        }

        if (TryComp<BasicEntityAmmoProviderComponent>(item, out var basicAmmoComp) && basicAmmoComp.Count != null && basicAmmoComp.Capacity != null)
        {
            if (basicAmmoComp.Count.Value + component.rechargeAmount > basicAmmoComp.Capacity.Value)
            {
                return;
            }
        }
        _doAfterSystem.TryStartDoAfter(new DoAfterArgs(EntityManager, user, component.rechargeTime, new SpellRechargeDoAfterEvent(), item, target: user, used: item)
        {
            NeedHand = true,
        });
    }

    private void AddRechargeVerb(EntityUid uid, SpellFocusComponent component, GetVerbsEvent<InteractionVerb> args)
    {
        if (args.Hands == null || !args.CanAccess || !args.CanInteract)
            return;

        if (!_hands.IsHolding((args.User, args.Hands), uid, out _))
            return;
        
        if(component.hasSpell)
        {
            InteractionVerb verb = new()
            {
                Text = Loc.GetString("spellcasting-recharge-verb"),
                Act = () => TryRecharge(uid, component, args.User)
            };
            args.Verbs.Add(verb);
        }
    }

    //specfic event list
    private void DisguiseFocusToggle(EntityUid uid, EntityUid item, DisguisableFocusComponent component)
    {
        if (component.NextUpdate < Timing.CurTime)
        {
            component.NextUpdate += TimeSpan.FromSeconds(1f);
            //so it doesnt swap uber fast
            _popup.PopupClient("oh gods", uid, uid);
            var meta = MetaData(item);
            if (TryComp(item, out ItemComponent? itemComp))
            {
                if(component.disguised)
                {
                    _itemSystem.CopyVisuals(item, component.UnDisguisedItemComp, itemComp);

                    _metaData.SetEntityName(item, component.UnDisguisedName, meta);
                    _metaData.SetEntityDescription(item, component.UnDisguisedDescription, meta);

                    _popup.PopupClient("event disquised happened", uid, uid);
                    _entities.RemoveComponents(item, component.Components);
                    //_entities.AddComponent<SpellFocusComponent>(item);
                } else {
                    _itemSystem.CopyVisuals(item, component.DisguisedItemComp, itemComp);

                    _metaData.SetEntityName(item, component.DisguisedName, meta);
                    _metaData.SetEntityDescription(item, component.DisguisedDescription, meta);

                    _popup.PopupClient("undisquised event happened", uid, uid);
                    _entities.RemoveComponent<SpellFocusComponent>(item);
                    _entities.AddComponents(item, component.Components, false);
                }
                component.disguised = !component.disguised;
            }
        }
        
    }

    private void OnDisguisableFocusToggle(DisguiseFocusEvent args)
    {
        if (args.Handled){
            return;
        }
        args.Handled = true;
        var FocusQuery = GetEntityQuery<DisguisableFocusComponent>();
        IEnumerable<EntityUid> handItems = _hands.EnumerateHeld(args.Performer);
        foreach (var heldItem in handItems)
        {
            if(FocusQuery.TryGetComponent(heldItem, out var comp))
            {
                DisguiseFocusToggle(args.Performer, heldItem, comp);
            }
        }  
    }

    private void OnArcaneKnockSpell(ArcaneKnockSpellEvent args)
    {
        if (args.Handled || !BeforeCastRequirmentCheck(args.Performer, args.spellSpCost))
        {
            args.Handled = true;
            return;
        }
        _oldMagic.Knock(args.Performer, args.Range);
        args.Handled = true;
    }

    private void OnRepulseAttractSpell(Entity<RepulseAttractComponent> ent, ref RepulseAttractSpellEvent args)
    {
        if (args.Handled || !BeforeCastRequirmentCheck(args.Performer, args.spellSpCost))
        {
            args.Handled = true;
            return;
        }

        var position = _xForm.GetMapCoordinates(args.Performer);
        args.Handled = _repulse.TryRepulseAttract(position, args.Performer, ent.Comp.Speed, ent.Comp.Range, ent.Comp.Whitelist, ent.Comp.CollisionMask);
    }  
}