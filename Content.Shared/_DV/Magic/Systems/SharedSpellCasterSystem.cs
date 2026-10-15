using System.Linq;
using Content.Shared.Administration.Logs;
using Content.Shared.Alert;
using Content.Shared.Rounding;
using Content.Shared.Rejuvenate;
using Content.Shared._DV.Magic.Components;
using Robust.Shared.Timing;

namespace Content.Shared._DV.Magic.Systems;

public abstract partial class SharedSoulSystem : EntitySystem
{
    [Dependency] protected readonly IGameTiming Timing = default!;
    [Dependency] private readonly ISharedAdminLogManager _adminLogger = default!;
    [Dependency] private readonly AlertsSystem _alerts = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SpellCasterComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<SpellCasterComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<SpellCasterComponent, RejuvenateEvent>(OnRejuvenate);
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
        if (!Resolve(uid, ref component, false) || component.Deleted)
            return;

        var severity = ContentHelpers.RoundToLevels(component.CurrentSp, component.MaxSp, 10);
        _alerts.ShowAlert(uid, component.SoulAlert, (short) severity);
    }

    //both consumes soul and checks if the spell can be cast
    public bool TryConsumeSoul(EntityUid uid, float value, SpellCasterComponent? component = null)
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
}