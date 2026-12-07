using System.Linq;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Body.Systems;
using Content.Server.Destructible;
using Content.Server.Mech.Components;
using Content.Shared.Atmos;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Mech;
using Content.Shared.Mech.Components;
using Content.Shared.Mech.Systems;
using Content.Shared.Power.EntitySystems;
using Content.Shared.Vehicle.Components;
using Robust.Server.GameObjects;

namespace Content.Server.Mech.Systems;

/// <inheritdoc/>
public sealed partial class ServerMechSystem : MechSystem
{
    [Dependency] private AtmosphereSystem _atmosphere = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private SharedBatterySystem _battery = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private DestructibleSystem _destructible = default!;

    [SubscribeLocalEvent]
    private void OnMapInit(EntityUid uid, MechComponent component, MapInitEvent args)
    {
        component.Integrity = component.MaxIntegrity;

        Vehicle.RefreshCanRun(uid);
        Dirty(uid, component);
    }

    [SubscribeLocalEvent]
    private void OnRemoveEquipmentMessage(EntityUid uid, MechComponent component, MechEquipmentRemoveMessage args)
    {
        var equip = GetEntity(args.Equipment);

        if (!Exists(equip) || Deleted(equip))
            return;

        if (!component.EquipmentContainer.ContainedEntities.Contains(equip))
            return;

        RemoveEquipment(uid, equip, component);
    }

    [SubscribeLocalEvent]
    private void RelayGrabberUiMessage(Entity<MechComponent> ent, ref MechGrabberEjectMessage args)
    {
        ReceiveEquipmentUiMessages(ent.Comp, args);
    }

    [SubscribeLocalEvent]
    private void RelaySoundboardUiMessage(Entity<MechComponent> ent, ref MechSoundboardPlayMessage args)
    {
        ReceiveEquipmentUiMessages(ent.Comp, args);
    }

    public override void UpdateUserInterface(EntityUid uid, MechComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return;

        base.UpdateUserInterface(uid, component);

        var ev = new MechEquipmentUiStateReadyEvent();
        foreach (var ent in component.EquipmentContainer.ContainedEntities)
        {
            RaiseLocalEvent(ent, ev);
        }

        var (batteryCharge, batteryMaxCharge) = _battery.GetCharge(uid);
        var healthFraction = 1f;
        if (TryComp<DamageableComponent>(uid, out var damageable) &&
            _destructible.TryGetDestroyedAt(uid, out var breakThreshold) &&
            breakThreshold is { } threshold &&
            threshold > FixedPoint2.Zero)
        {
            healthFraction = Math.Clamp(
                1f - (_damageable.GetTotalDamage((uid, damageable)) / threshold).Float(),
                0f,
                1f);
        }

        var state = new MechBoundUiState
        {
            EquipmentStates = ev.States,
            Battery = new MechBatteryUiState(batteryCharge, batteryMaxCharge),
            HealthFraction = healthFraction
        };

        _ui.SetUiState(uid, MechUiKey.Key, state);
    }

    public override void BreakMech(EntityUid uid, MechComponent? component = null)
    {
        if (!TryComp<MechComponent>(uid, out var mech) || mech.State == MechState.Broken)
            return;

        base.BreakMech(uid, mech);
        _ui.CloseUi(uid, MechUiKey.Key);
    }

    #region Atmos Handling
    [SubscribeLocalEvent]
    private void OnInhale(Entity<VehicleOperatorComponent> ent, ref InhaleLocationEvent args)
    {
        if (ent.Comp.Vehicle is not { } vehicle ||
            !TryComp<MechComponent>(vehicle, out var mech) ||
            !TryComp<MechAirComponent>(vehicle, out var mechAir))
        {
            return;
        }

        if (mech.Airtight)
            args.Gas = mechAir.Air;
    }

    [SubscribeLocalEvent]
    private void OnExhale(Entity<VehicleOperatorComponent> ent, ref ExhaleLocationEvent args)
    {
        if (ent.Comp.Vehicle is not { } vehicle ||
            !TryComp<MechComponent>(vehicle, out var mech) ||
            !TryComp<MechAirComponent>(vehicle, out var mechAir))
        {
            return;
        }

        if (mech.Airtight)
            args.Gas = mechAir.Air;
    }

    [SubscribeLocalEvent]
    private void OnExpose(Entity<VehicleOperatorComponent> ent, ref AtmosExposedGetAirEvent args)
    {
        if (args.Handled || ent.Comp.Vehicle is not { } vehicle)
            return;

        if (!TryComp(vehicle, out MechComponent? mech))
            return;

        if (mech.Airtight && TryComp(vehicle, out MechAirComponent? air))
        {
            args.Handled = true;
            args.Gas = air.Air;
            return;
        }

        args.Gas = _atmosphere.GetContainingMixture(vehicle, excite: args.Excite);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnGetFilterAir(Entity<MechAirComponent> ent, ref GetFilterAirEvent args)
    {
        if (args.Air != null)
            return;

        // only airtight mechs get internal air
        if (!TryComp<MechComponent>(ent.Owner, out var mech) || !mech.Airtight)
            return;

        args.Air = ent.Comp.Air;
    }
    #endregion
}
