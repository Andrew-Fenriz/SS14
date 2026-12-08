using Content.Server.Atmos.Components;
using Content.Server.Body.Systems;
using Content.Shared.Atmos;
using Robust.Shared.Containers;

namespace Content.Server.Atmos.EntitySystems;

public sealed partial class ContainerAirSystem : EntitySystem
{
    [Dependency] private SharedContainerSystem _containers = default!;

    [SubscribeLocalEvent]
    private static void OnComponentInit(Entity<ContainerAirComponent> ent, ref ComponentInit args)
    {
        var volume = ent.Comp.AirVolume;
        if (!float.IsFinite(volume) || volume <= 0f)
        {
            throw new InvalidOperationException($"Container air volume must be finite and greater than zero, but was {volume}.");
        }

        ent.Comp.Air.Volume = volume;
    }

    /// <summary>
    /// Gets the existing air mixture for an entity, if it has a <see cref="ContainerAirComponent"/>.
    /// </summary>
    /// <remarks>
    /// This doesn't create or reset a mixture. The returned mixture is the live store, so callers can work with it directly.
    /// </remarks>
    /// <param name="uid">The entity whose air store to look up.</param>
    /// <param name="air">The stored mixture when one exists.</param>
    /// <returns><see langword="true"/> when the entity has air; otherwise, <see langword="false"/>.</returns>
    public bool TryGetAir(EntityUid uid, out GasMixture air)
    {
        if (!TryComp<ContainerAirComponent>(uid, out var component))
        {
            air = null!;
            return false;
        }

        air = component.Air;
        return true;
    }

    /// <summary>
    /// Gets the existing air mixture for an entity if its air store is airtight.
    /// </summary>
    /// <param name="uid">The entity whose airtight air store to look up.</param>
    /// <param name="air">The stored mixture when an airtight store exists.</param>
    /// <returns><see langword="true"/> when the entity has an airtight air store; otherwise, <see langword="false"/>.</returns>
    public bool TryGetAirtightAir(EntityUid uid, out GasMixture air)
    {
        if (!TryComp<ContainerAirComponent>(uid, out var component) || !component.Airtight)
        {
            air = null!;
            return false;
        }

        air = component.Air;
        return true;
    }

    /// <summary>
    /// Finds the nearest airtight air store in the chain of containers holding an entity.
    /// </summary>
    /// <remarks>
    /// Only actual container relationships are followed. A containing entity without a <see cref="ContainerAirComponent"/>
    /// is treated as an unknown boundary, so the search stops there rather than crossing a potentially sealed container.
    /// Containers with an air store explicitly marked as non-airtight are skipped.
    /// </remarks>
    /// <param name="uid">The contained entity whose atmosphere to find.</param>
    /// <param name="air">The nearest available mixture when one exists.</param>
    /// <returns><see langword="true"/> when an airtight container air store is found; otherwise, <see langword="false"/>.</returns>
    public bool TryGetAirFor(EntityUid uid, out GasMixture air)
    {
        foreach (var container in _containers.GetContainingContainers((uid, null)))
        {
            if (!TryComp<ContainerAirComponent>(container.Owner, out var component))
            {
                air = null!;
                return false;
            }

            if (!component.Airtight)
                continue;

            air = component.Air;
            return true;
        }

        air = null!;
        return false;
    }

    [SubscribeLocalEvent]
    private void OnInhaleLocation(Entity<TransformComponent> ent, ref InhaleLocationEvent args)
    {
        if (args.Gas != null)
            return;

        if (TryGetAirFor(ent.Owner, out var air))
            args.Gas = air;
    }

    [SubscribeLocalEvent]
    private void OnExhaleLocation(Entity<TransformComponent> ent, ref ExhaleLocationEvent args)
    {
        if (args.Gas != null)
            return;

        if (TryGetAirFor(ent.Owner, out var air))
            args.Gas = air;
    }

    [SubscribeLocalEvent]
    private void OnGetAir(Entity<TransformComponent> ent, ref AtmosExposedGetAirEvent args)
    {
        if (args.Handled || !TryGetAirFor(ent.Owner, out var air))
            return;

        args.Gas = air;
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private static void OnGetFilterAir(Entity<ContainerAirComponent> ent, ref GetFilterAirEvent args)
    {
        if (args.Air != null || !ent.Comp.Airtight)
            return;

        args.Air = ent.Comp.Air;
    }
}
