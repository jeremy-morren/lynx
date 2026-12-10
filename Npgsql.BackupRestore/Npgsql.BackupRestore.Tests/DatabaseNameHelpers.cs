using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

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
        return $"{callerName}_{string.Join("_", args)}_{FrameworkName}".ToLowerInvariant();
    }
    
    /// <summary>
    /// The runtime framework version, used to keep database names unique across target frameworks.
    /// </summary>
    public static string FrameworkName { get; } = RuntimeInformation.FrameworkDescription.Replace(".NET ", "").Replace(".","_");
}