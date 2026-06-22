using System.Collections.Concurrent;
using Shared.SeedData.Models;

namespace Shared.SeedData;

/// <summary>
/// Caches a single generated <see cref="SeedDataSet"/> per firm type so that both
/// services share an identical, relationally-consistent dataset for a given flavor.
/// </summary>
public static class SeedDataProvider
{
    private static readonly ConcurrentDictionary<FirmType, SeedDataSet> Cache = new();

    public static SeedDataSet Get(FirmType firmType) =>
        Cache.GetOrAdd(firmType, SeedDataGenerator.Generate);

    /// <summary>Resolve a firm type from configuration (e.g., the FIRM_TYPE env var) and return its dataset.</summary>
    public static SeedDataSet GetFromConfig(string? firmTypeValue) =>
        Get(FirmProfile.Parse(firmTypeValue));
}
