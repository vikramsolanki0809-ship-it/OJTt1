using System.ComponentModel.DataAnnotations;

namespace ProductManagementAPI.Configuration;

public sealed class CacheSettings
{
    public const string SectionName = "CacheSettings";

    [Range(1, 86400)]
    public int ProductExpirationSeconds { get; set; }

    [Range(1, 86400)]
    public int CategoryExpirationSeconds { get; set; }
}
