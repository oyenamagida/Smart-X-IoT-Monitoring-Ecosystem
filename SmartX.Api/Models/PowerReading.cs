namespace SmartX.Api.Models;

public struct PowerReading
{
    public double Watts { get; }

    public PowerReading(double watts)
    {
        Watts = watts;
    }

    public static PowerReading operator +(PowerReading a, PowerReading b)
    {
        return new PowerReading(a.Watts + b.Watts);
    }

    public static PowerReading operator -(PowerReading a, PowerReading b)
    {
        return new PowerReading(a.Watts - b.Watts);
    }

    public static bool operator >(PowerReading a, PowerReading b)
    {
        return a.Watts > b.Watts;
    }

    public static bool operator <(PowerReading a, PowerReading b)
    {
        return a.Watts < b.Watts;
    }

    public override string ToString()
    {
        return $"{Watts} W";
    }
}
