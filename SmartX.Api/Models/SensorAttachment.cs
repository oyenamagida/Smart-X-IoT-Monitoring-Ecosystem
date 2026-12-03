namespace SmartX.Api.Models;

public sealed class SensorAttachment
{

public Guid Id {get; set;}
public string FileName {get; set;} = string.Empty;
public string classontentType{get; set;} = string.Empty;
public string? FilePath{get; set;}
public byte[]? BlobData {get; set;}
public DateTime UploadedAt {get; set;} = DateTime.UtcNow;

//FK
public Guid SensorId {get; set;}
public Sensor Sensor {get; set;} = null!;

}