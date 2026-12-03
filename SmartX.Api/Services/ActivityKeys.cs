using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>Builds the normalised event keys that act as states of the transition map.</summary>
public static class ActivityKeys
{
    public const string AlertPrefix = "ALERT:";
    public const string CommandPrefix = "CMD:";
    public const string SearchPrefix = "SEARCH:";

    public static string Alert(AlertType type, string mac) => $"{AlertPrefix}{type}:{mac.ToUpperInvariant()}";
    public static string Command(CommandType type, string? mac) => $"{CommandPrefix}{type}:{(mac ?? "*").ToUpperInvariant()}";
    public static string Search(string text) => $"{SearchPrefix}{text.Trim().ToLowerInvariant()}";
}
