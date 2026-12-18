namespace ANQS.COMP019.Web.Models;

/// <summary>
/// Configurable section and institution labels so KOKU works across any class or program.
/// </summary>
public sealed class KokuAppOptions
{
    public string SectionName { get; set; } = "BSCS 2-5";
    public string Institution { get; set; } = "PUP";
}
