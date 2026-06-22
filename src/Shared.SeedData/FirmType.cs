namespace Shared.SeedData;

/// <summary>
/// The professional-services firm flavor that shapes departments, titles, and terminology.
/// Selected at runtime via the FIRM_TYPE environment variable.
/// </summary>
public enum FirmType
{
    Legal,
    Advisory
}
