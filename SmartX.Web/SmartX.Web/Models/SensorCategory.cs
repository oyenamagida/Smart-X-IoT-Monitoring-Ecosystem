namespace SmartX.Web.Models;

// Mirrors SmartX.Api.Models.SensorCategory. Kept as a plain enum here since
// SmartX.Web does not reference SmartX.Api's Models assembly — per the
// handover doc, the two projects only share the DTO shape, not the code.
public enum SensorCategory
{
    Environmental,
    PowerConsumption,
    Actuator
}
