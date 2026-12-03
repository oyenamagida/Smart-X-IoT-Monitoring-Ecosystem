namespace SmartX.Api.Models;

/// <summary>A vertex in the mesh network graph: either the central gateway or an ESP32-style sensor/actuator.</summary>
public enum MeshNodeRole
{
    Gateway,
    Sensor
}

/// <summary>
/// Online/Down is not stored here for sensor nodes: it is derived live from <see cref="IActiveAlertStore"/>
/// (the Part 2 disconnected set), see <c>MeshService</c>. This enum is only used to report that derived value.
/// </summary>
public enum MeshNodeStatus
{
    Online,
    Down
}

/// <summary>
/// Static topology metadata for one mesh node. Seeded once at startup and never mutated afterwards
/// (status is computed on read, not stored here), so no locking is needed on the fields themselves.
/// </summary>
public sealed class MeshNode
{
    /// <summary>Natural key, same MAC used by the registered <see cref="Sensor"/>/<see cref="DeviceState"/> for this node (empty for the gateway, which is not a registered device).</summary>
    public string Mac { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public MeshNodeRole Role { get; init; }

    /// <summary>Drawing coordinates for the topology SVG (arbitrary units, not geographic).</summary>
    public double X { get; init; }
    public double Y { get; init; }
}
