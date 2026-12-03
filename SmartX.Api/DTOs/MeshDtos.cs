using SmartX.Api.Models;

namespace SmartX.Api.DTOs;

public sealed class MeshNodeDto
{
    public string Mac { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public MeshNodeRole Role { get; set; }
    public MeshNodeStatus Status { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
}

public sealed class MeshEdgeDto
{
    public string FromMac { get; set; } = string.Empty;
    public string ToMac { get; set; } = string.Empty;
    public double Weight { get; set; }
    public double SignalStrength { get; set; }
}

public sealed class MeshTopologyDto
{
    public string GatewayMac { get; set; } = string.Empty;
    public IReadOnlyList<MeshNodeDto> Nodes { get; set; } = Array.Empty<MeshNodeDto>();
    public IReadOnlyList<MeshEdgeDto> Edges { get; set; } = Array.Empty<MeshEdgeDto>();
}

public sealed class MeshConnectedResultDto
{
    public string StartMac { get; set; } = string.Empty;
    public IReadOnlyList<string> Connected { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Down { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Unreachable { get; set; } = Array.Empty<string>();
}

public sealed class MeshMstEdgeDto
{
    public string FromMac { get; set; } = string.Empty;
    public string ToMac { get; set; } = string.Empty;
    public double Weight { get; set; }
}

public sealed class MeshMstResultDto
{
    public string Algorithm { get; set; } = "Prim's (priority queue)";
    public string RootMac { get; set; } = string.Empty;
    public IReadOnlyList<MeshMstEdgeDto> Edges { get; set; } = Array.Empty<MeshMstEdgeDto>();
    public double TotalWeight { get; set; }
    public IReadOnlyList<string> UnreachableMacs { get; set; } = Array.Empty<string>();
}

public sealed class MeshRouteResultDto
{
    public string Mac { get; set; } = string.Empty;
    public MeshNodeStatus Status { get; set; }

    public bool PrimaryAvailable { get; set; }
    public IReadOnlyList<string>? PrimaryHops { get; set; }
    public int? PrimaryHopCount { get; set; }
    public double? PrimaryCost { get; set; }

    public bool UsedAlternative { get; set; }
    public IReadOnlyList<string>? AlternativeHops { get; set; }
    public int? AlternativeHopCount { get; set; }
    public double? AlternativeCost { get; set; }

    public string? Message { get; set; }
}

public sealed class MeshNodeActionResultDto
{
    public string Mac { get; set; } = string.Empty;
    public MeshNodeStatus Status { get; set; }
}

/// <summary>Hub event payload for <see cref="RealtimeEvents.TopologyChanged"/>.</summary>
public sealed class TopologyChangedEventDto
{
    public string MacAddress { get; set; } = string.Empty;
    public MeshNodeStatus Status { get; set; }
    public DateTime Timestamp { get; set; }
}
