using Content.Server.Atmos.EntitySystems;
using Content.Shared.Atmos;

namespace Content.Server.Atmos.Components;

/// <summary>
/// Stores a container's air mixture. <see cref="Airtight"/> controls whether it is exposed as an internal atmosphere.
/// </summary>
[RegisterComponent, Access(typeof(ContainerAirSystem))]
public sealed partial class ContainerAirComponent : Component
{
    /// <summary>
    /// Volume of <see cref="Air"/> when this component initializes.
    /// Set it in the prototype or before adding the component at runtime.
    /// </summary>
    [DataField(required: true)]
    public float AirVolume;

    /// <summary>
    /// Whether this air is treated as the container's internal atmosphere.
    /// </summary>
    [DataField]
    public bool Airtight = true;

    /// <summary>
    /// The container's current gas mixture.
    /// </summary>
    [DataField]
    public GasMixture Air { get; set; } = new();
}
