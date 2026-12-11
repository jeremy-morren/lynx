using System.Data;
using System.Data.Common;
using System.Text.Json;

namespace Npgsql.BackupRestore.DataDump;

/// <summary>
/// The current value of a postgres sequence
/// </summary>
internal class PgSequence
{
    /// <summary>Sequence schema</summary>
    public required string Schema { get; init; }

    /// <summary>Sequence name</summary>
    public required string Sequence { get; init; }

    /// <summary>
    /// The last value returned by the sequence, or <c>null</c> if the sequence has not been used
    /// </summary>
    public long? LastValue { get; init; }

    /// <summary>The start value of the sequence</summary>
    public long StartValue { get; init; }

    public override string ToString() => $"{Schema}.{Sequence}";

    public static PgSequence FromReader(DbDataReader reader) => new()
    {
        Schema = reader.GetString(nameof(Schema)),
        Sequence = reader.GetString(nameof(Sequence)),
        LastValue = reader.IsDBNull(nameof(LastValue)) ? null : reader.GetInt64(nameof(LastValue)),
        StartValue = reader.GetInt64(nameof(StartValue))
    };

    #region Json

    public string ToJson() => JsonSerializer.Serialize(this);

    public static PgSequence FromJson(string json) =>
        JsonSerializer.Deserialize<PgSequence>(json) ?? throw new InvalidDataException("Invalid sequence");

    /// <summary>
    /// Gets whether a dump entry is a sequence (rather than a table)
    /// </summary>
    public static bool IsSequence(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.ValueKind == JsonValueKind.Object
               && doc.RootElement.TryGetProperty(nameof(Sequence), out _);
    }

    #endregion

    #region Restore

    /// <summary>
    /// Sets the sequence to its backed-up value. An unused sequence is reset to its start value.
    /// </summary>
    public async Task RestoreAsync(NpgsqlConnection connection, CancellationToken ct)
    {
        await using var cmd = CreateSetValCommand(connection);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>
    /// Sets the sequence to its backed-up value. An unused sequence is reset to its start value.
    /// </summary>
    public void Restore(NpgsqlConnection connection)
    {
        using var cmd = CreateSetValCommand(connection);
        cmd.ExecuteNonQuery();
    }

    private NpgsqlCommand CreateSetValCommand(NpgsqlConnection connection)
    {
        var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT pg_catalog.setval(@sequence::regclass, @value, @isCalled)";
        cmd.Parameters.AddWithValue("sequence", $"{QuoteIdentifier(Schema)}.{QuoteIdentifier(Sequence)}");
        cmd.Parameters.AddWithValue("value", LastValue ?? StartValue);
        cmd.Parameters.AddWithValue("isCalled", LastValue.HasValue);
        return cmd;
    }

    private static string QuoteIdentifier(string identifier) => $"\"{identifier.Replace("\"", "\"\"")}\"";

    #endregion
}
