using Content.Server.Atmos.EntitySystems;
using Content.Shared.Atmos;

namespace Content.Server.Atmos.Components;

/// <summary>
/// Keeps the gas mixture for an entity with its own pocket of air; the device's system decides how that air is used.
/// </summary>
[RegisterComponent, Access(typeof(ContainerAirSystem))]
public sealed partial class ContainerAirComponent : Component
{
    /// <summary>
    /// The volume assigned to <see cref="Air"/> when this component initializes.
    /// Set it in the prototype, or before adding the component at runtime.
    /// </summary>
    [DataField(required: true)] public float AirVolume;

    /// <summary>
    /// Whether entities inside this container can use its air as their atmosphere.
    /// </summary>
    [DataField] public bool Airtight = true;

    /// <summary>
    /// The entity's current gas mixture. It stays the same mixture as air is used or replenished.
    /// </summary>
    public GasMixture Air { get; set; } = new();
}
