using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Npgsql.BackupRestore.Tests;

public static class DatabaseNameHelpers
{
    /// <summary>
    /// Gets a unique database name for a test based on the test method name, arguments, and runtime identifier.
    /// </summary>
    public static string GetDatabaseName([CallerMemberName] string? callerName = null) =>
        GetDatabaseName([], callerName);
    
    /// <summary>
    /// Gets a unique database name for a test based on the test method name, arguments, and runtime identifier.
    /// </summary>
    public static string GetDatabaseName(object[] args, [CallerMemberName] string? callerName = null)
    {
        callerName.ShouldNotBeNullOrEmpty();
        return WithFrameworkName($"{callerName}_{string.Join("_", args)}");
    }

    /// <summary>
    /// Appends the runtime identifier to a database name, so that it is unique across target frameworks.
    /// </summary>
    /// <remarks>
    /// PostgreSQL truncates identifiers to 63 characters, which would cut off the runtime identifier.
    /// Longer names are shortened, with a hash of the full name to keep them unique.
    /// </remarks>
    public static string WithFrameworkName(string name)
    {
        name = name.ToLowerInvariant();
        var result = $"{name}_{FrameworkName}";
        if (result.Length <= MaxLength)
            return result;

        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name)))[..8].ToLowerInvariant();
        var suffix = $"_{hash}_{FrameworkName}";
        return name[..(MaxLength - suffix.Length)] + suffix;
    }

    private const int MaxLength = 63;

    /// <summary>
    /// The runtime framework version, used to keep database names unique across target frameworks.
    /// </summary>
    public static string FrameworkName { get; } = RuntimeInformation.FrameworkDescription.Replace(".NET ", "").Replace(".","_").ToLowerInvariant();
}
