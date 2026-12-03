using Microsoft.AspNetCore.Components.Forms;
using System.ComponentModel.DataAnnotations;

namespace SmartX.Web.Models;

// This is a Blazor-side view model, not a direct copy of CreateSensorDto.
// The backend's CreateSensorDto uses IFormFile (ASP.NET Core MVC model
// binding); Blazor Server's file picker instead yields IBrowserFile. The
// mapping into an actual multipart/form-data request matching
// CreateSensorDto happens in SensorApiClient.CreateAsync.
public class SensorRegistrationFormModel
{
    [Required(ErrorMessage = "MAC address is required.")]
    [RegularExpression(@"^([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}$",
        ErrorMessage = "Enter a MAC address in the form AA:BB:CC:DD:EE:FF.")]
    public string MacAddress { get; set; } = string.Empty;

    public SensorCategory Category { get; set; } = SensorCategory.Environmental;

    // Cascading chain, index 0 = most specific (Sub-Zone), last = most
    // general (Facility). Built into a nested DeploymentLocationDto chain
    // before submission. Supports 1–3 levels per the handover spec.
    public List<string> LocationChain { get; set; } = new() { string.Empty };

    public List<IBrowserFile> Attachments { get; set; } = new();
}
