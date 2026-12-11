namespace Npgsql.BackupRestore.Tests;

public class PgBackupRestoreTests : PgToolTestsBase
{
    [Theory]
    [MemberData(nameof(GetBackupOptions))]
    public async Task RoundTrip(PgBackupOptions options)
    {
        var database = DatabaseNameHelpers.GetDatabaseName([Guid.NewGuid().ToString("N")]);
        CleanDatabase(database);

        // Start the timeout after setup, since creating and dropping databases can be slow
        var ct = new CancellationTokenSource(TimeSpan.FromSeconds(20)).Token;
        
        var path = Path.GetTempFileName();
        DeleteFileOrDirectory(path);
        options.FileName = path;
        
        try
        {
            await PgBackup.BackupAsync(MasterConnString, options, Database, ct);

            if (options.Format != PgBackupFormat.Directory)
                new FileInfo(path).Exists.ShouldBeTrue();
            else
                Directory.Exists(path).ShouldBeTrue();

            if (options.Format == PgBackupFormat.Plain)
            {
                // We should be able to execute the SQL file directly
                var sql = await File.ReadAllTextAsync(path, ct);
                ExecuteNonQuery($"{MasterConnString};Database={database}", sql);
            }
            else
            {
                // For other formats, restore via pg_restore
                var restoreOpts = new PgRestoreOptions()
                {
                    Database = database,
                    Clean = true,
                    IfExists = true
                };
                await PgRestore.RestoreAsync(MasterConnString, restoreOpts, path, ct);
            }

            ExecuteScalar($"{MasterConnString};Database={database}", 
                    "SELECT COUNT(*) FROM information_schema.tables WHERE table_type = 'BASE TABLE'")
                .ShouldBeOfType<long>().ShouldBePositive();

            DropDatabase(database);
        }
        finally
        {
            DeleteFileOrDirectory(path);
        }
    }

    public static TheoryData<PgBackupOptions> GetBackupOptions() => new()
    {
        new PgBackupOptions()
        {
            Format = PgBackupFormat.Plain,
            NoOwner = true,
            NoPrivileges = true,
            Inserts = true,
        },
        new PgBackupOptions()
        {
            Format = PgBackupFormat.Plain,
            ColumnInserts = true,
        },
        new PgBackupOptions()
        {
            Format = PgBackupFormat.Custom,
            Compression = "zstd",
            IncludeBlobs = true,
        },
        new PgBackupOptions()
        {
            Format = PgBackupFormat.Tar,
            Schema = "public",
        },
        new PgBackupOptions()
        {
            Format = PgBackupFormat.Directory,
            Compression = "5",
            Schema = "public",
        }
    };
}