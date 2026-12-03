using System.Globalization;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>
/// Parses raw string telemetry into the strongly typed <see cref="TelemetryPacket{T}"/> and converts it to a
/// <see cref="SensorReading"/>. Parsing is culture invariant so "45.5" works on machines whose locale uses a comma.
/// </summary>
public static class TelemetryParser
{
    /// <summary>Throws <see cref="ArgumentException"/> when the raw value does not match the declared type.</summary>
    public static void Validate(TelemetryValueType valueType, string rawValue)
    {
        var ok = valueType switch
        {
            TelemetryValueType.Float => float.TryParse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture, out _),
            TelemetryValueType.Int => int.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out _),
            TelemetryValueType.Bool => bool.TryParse(rawValue, out _),
            _ => throw new ArgumentException("Unsupported value type.")
        };

        if (!ok)
            throw new ArgumentException($"Value '{rawValue}' is not a valid {valueType}.");
    }

    /// <summary>Numeric view of a value (bools become 1/0) used for threshold checks.</summary>
    public static double ToDouble(TelemetryValueType valueType, string rawValue) => valueType switch
    {
        TelemetryValueType.Bool => bool.Parse(rawValue) ? 1 : 0,
        TelemetryValueType.Int => int.Parse(rawValue, CultureInfo.InvariantCulture),
        _ => float.Parse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture)
    };

    /// <summary>Builds the typed packet and converts it to the stored reading.</summary>
    public static SensorReading ToReading(Guid packetId, Guid sensorId, DateTime timestamp,
        string metricName, TelemetryValueType valueType, string rawValue)
    {
        switch (valueType)
        {
            case TelemetryValueType.Float:
            {
                var packet = new TelemetryPacket<float>
                {
                    Id = packetId, SensorId = sensorId, Timestamp = timestamp,
                    Value = float.Parse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture)
                };
                return Convert(packet, metricName, valueType, packet.Value.ToString(CultureInfo.InvariantCulture));
            }
            case TelemetryValueType.Int:
            {
                var packet = new TelemetryPacket<int>
                {
                    Id = packetId, SensorId = sensorId, Timestamp = timestamp,
                    Value = int.Parse(rawValue, CultureInfo.InvariantCulture)
                };
                return Convert(packet, metricName, valueType, packet.Value.ToString(CultureInfo.InvariantCulture));
            }
            case TelemetryValueType.Bool:
            {
                var packet = new TelemetryPacket<bool> { Id = packetId, SensorId = sensorId, Timestamp = timestamp, Value = bool.Parse(rawValue) };
                return Convert(packet, metricName, valueType, packet.Value.ToString());
            }
            default:
                throw new ArgumentException("Unsupported value type.");
        }
    }

    private static SensorReading Convert<T>(TelemetryPacket<T> packet, string metricName, TelemetryValueType valueType, string value) =>
        new()
        {
            Id = packet.Id,
            SensorId = packet.SensorId,
            Timestamp = packet.Timestamp,
            MetricName = metricName,
            ValueType = valueType,
            Value = value,
            Unit = packet.Unit
        };
}
