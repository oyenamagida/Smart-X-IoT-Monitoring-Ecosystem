namespace SmartX.Web.Models;

// Mirrors SmartX.Api.DTOs.MeshDtos (Part 3). The frontend only ever talks HTTP/SignalR to the API, never
// shares assemblies with it, so these shapes are duplicated here like every other DTO in this folder.

public enum MeshNodeRole
{
    Gateway,
    Sensor
}

public enum MeshNodeStatus
{
    Online,
    Down
}

public class MeshNodeDto
{
    public string Mac { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public MeshNodeRole Role { get; set; }
    public MeshNodeStatus Status { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
}

public class MeshEdgeDto
{
    public string FromMac { get; set; } = string.Empty;
    public string ToMac { get; set; } = string.Empty;
    public double Weight { get; set; }
    public double SignalStrength { get; set; }
}

public class MeshTopologyDto
{
    public string GatewayMac { get; set; } = string.Empty;
    public List<MeshNodeDto> Nodes { get; set; } = new();
    public List<MeshEdgeDto> Edges { get; set; } = new();
}

public class MeshConnectedResultDto
{
    public string StartMac { get; set; } = string.Empty;
    public List<string> Connected { get; set; } = new();
    public List<string> Down { get; set; } = new();
    public List<string> Unreachable { get; set; } = new();
}

public class MeshMstEdgeDto
{
    public string FromMac { get; set; } = string.Empty;
    public string ToMac { get; set; } = string.Empty;
    public double Weight { get; set; }
}

public class MeshMstResultDto
{
    public string Algorithm { get; set; } = string.Empty;
    public string RootMac { get; set; } = string.Empty;
    public List<MeshMstEdgeDto> Edges { get; set; } = new();
    public double TotalWeight { get; set; }
    public List<string> UnreachableMacs { get; set; } = new();
}

public class MeshRouteResultDto
{
    public string Mac { get; set; } = string.Empty;
    public MeshNodeStatus Status { get; set; }

    public bool PrimaryAvailable { get; set; }
    public List<string>? PrimaryHops { get; set; }
    public int? PrimaryHopCount { get; set; }
    public double? PrimaryCost { get; set; }

    public bool UsedAlternative { get; set; }
    public List<string>? AlternativeHops { get; set; }
    public int? AlternativeHopCount { get; set; }
    public double? AlternativeCost { get; set; }

    public string? Message { get; set; }
}

public class MeshNodeActionResultDto
{
    public string Mac { get; set; } = string.Empty;
    public MeshNodeStatus Status { get; set; }
}

/// <summary>SignalR payload for HubEvents.TopologyChanged.</summary>
public class TopologyChangedEventDto
{
    public string MacAddress { get; set; } = string.Empty;
    public MeshNodeStatus Status { get; set; }
    public DateTime Timestamp { get; set; }
}
