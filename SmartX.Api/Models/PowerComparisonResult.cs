namespace SmartX.Api.Models;

public class PowerComparisonResult
{
    public PowerReading Sensor1Reading { get; set; }
    public PowerReading Sensor2Reading { get; set; }
    public PowerReading AggregateLoad { get; set; }
    public PowerReading Difference { get; set; }
    public bool Sensor1HasHigherLoad { get; set; }
}