using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using Npgsql.BackupRestore.Commands;

namespace Npgsql.BackupRestore.Tests;

[SuppressMessage("Performance", "SYSLIB1045:Convert to \'GeneratedRegexAttribute\'.")]
public class PgToolTestsBase
{
    protected const string MasterConnString =  SampleDatabase.MasterConnString;
    protected static readonly string Database = SampleDatabase.DatabaseName;
    protected static readonly string ConnString = SampleDatabase.ConnString;

    static PgToolTestsBase()
    {
        SampleDatabase.EnsureCreated();
    }

    /// <summary>
    /// Gets all option names for the given tool, by running --help
    /// </summary>
    protected static List<string> GetOptionNames(string tool)
    {
        var help = ShortCmdRunner.Run(tool, "--help");
        // Extract all actual names from the help, and ensure all option names are present
        var optionNames = Regex.Matches(help, @"(?<=\W)--[\w|-]+(?=[\W|=])").Select(m => m.Value).ToList();
        optionNames.Should().HaveCountGreaterThan(1);
        optionNames.ShouldAllBe(n => n.StartsWith("--"));
        return optionNames;
    }

    /// <summary>
    /// Removes the <c>\restrict</c> and <c>\unrestrict</c> psql meta-commands that pg_dump (17.6+, 16.10+, etc.)
    /// writes to plain dumps. Only psql understands them, and the key in them is random for every dump.
    /// </summary>
    protected static string StripRestrictCommands(string sql) =>
        Regex.Replace(sql, @"^\\(un)?restrict .*(\r?\n)?", "", RegexOptions.Multiline);

    /// <summary>
    /// Reads a plain dump, decompressing it if it is gzipped, without the <c>\restrict</c> commands
    /// </summary>
    protected static string ReadPlainDump(byte[] dump)
    {
        using var input = new MemoryStream(dump);
        using Stream stream = dump is [0x1f, 0x8b, ..] ? new GZipStream(input, CompressionMode.Decompress) : input;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return StripRestrictCommands(reader.ReadToEnd());
    }

    protected static object? ExecuteScalar(string connString, string sql)
    {
        using var conn = new NpgsqlConnection(connString);
        if (conn.State != ConnectionState.Open)
            conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = StripRestrictCommands(sql);
        return cmd.ExecuteScalar();
    }

    protected static void ExecuteNonQuery(string connString, string sql)
    {
        using var conn = new NpgsqlConnection(connString);
        if (conn.State != ConnectionState.Open)
            conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = StripRestrictCommands(sql);
        cmd.ExecuteNonQuery();
    }
    
    /// <summary>
    /// Drops and recreates the given database
    /// </summary>
    /// <param name="dbName"></param>
    protected static void CleanDatabase(string dbName)
    {
        DropDatabase(dbName);
        ExecuteNonQuery(MasterConnString, $"CREATE DATABASE \"{dbName}\"");
    }
    
    /// <summary>
    /// Drops and recreates the given database
    /// </summary>
    /// <param name="dbName"></param>
    protected static void DropDatabase(string dbName)
    {
        try
        {
            ExecuteNonQuery(MasterConnString, $"DROP DATABASE \"{dbName}\" WITH (FORCE)");
        }
        catch (NpgsqlException e) when (e.SqlState == "3D000")
        {
            // Database doesn't exist, ignore
        }
    }
    
    protected static void DeleteFileOrDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, true);
        else if (File.Exists(path))
            File.Delete(path);
    }
}