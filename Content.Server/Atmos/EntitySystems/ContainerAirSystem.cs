using Content.Server.Atmos.Components;
using Content.Shared.Atmos;
using Robust.Shared.Containers;

namespace Content.Server.Atmos.EntitySystems;

/// <summary>
/// Provides access to stored container air and exposes airtight mixtures to atmosphere consumers.
/// </summary>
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
    /// Gets an entity's stored air mixture.
    /// </summary>
    /// <remarks>
    /// Returns the live mixture; it doesn't create or reset one.
    /// </remarks>
    /// <param name="uid">The entity to check.</param>
    /// <param name="air">The mixture, if the entity has one.</param>
    /// <returns>True if the entity has a container air store; otherwise, false.</returns>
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
    /// Gets an entity's stored air mixture if its air store is airtight.
    /// </summary>
    /// <param name="uid">The entity to check.</param>
    /// <param name="air">The mixture, if the entity has an airtight air store.</param>
    /// <returns>True if the entity has an airtight air store; otherwise, false.</returns>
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
    /// Finds the nearest airtight air store in an entity's container chain.
    /// </summary>
    /// <remarks>
    /// The search follows actual container relationships, from the nearest container outward. A container without a
    /// <see cref="ContainerAirComponent"/> stops the search; containers with a non-airtight air store are skipped.
    /// </remarks>
    /// <param name="uid">The entity whose atmosphere to find.</param>
    /// <param name="air">The nearest airtight mixture, if one is found.</param>
    /// <returns>True if an airtight air store is found; otherwise, false.</returns>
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
