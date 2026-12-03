namespace SmartX.Web.Models;

public class PowerComparisonResult
{
    public PowerReading Sensor1Reading { get; set; } = new();
    public PowerReading Sensor2Reading { get; set; } = new();
    public PowerReading AggregateLoad { get; set; } = new();
    public PowerReading Difference { get; set; } = new();
    public bool Sensor1HasHigherLoad { get; set; }
}

public class PowerReading
{
    public double Watts { get; set; }
}