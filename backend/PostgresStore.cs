using Npgsql;
namespace EnterpriseCore;

public sealed class PostgresStore(NpgsqlDataSource source)
{
    static Purchase Read(NpgsqlDataReader row) => new(row.GetGuid(0), row.GetString(1), row.GetDecimal(2), row.GetString(3), row.GetInt32(4));

    public async Task<List<Purchase>> List(CancellationToken token)
    {
        await using var cmd = source.CreateCommand("SELECT id,title,amount,status,version FROM purchases ORDER BY created_at DESC,id LIMIT 200");
        await using var row = await cmd.ExecuteReaderAsync(token);
        var result = new List<Purchase>();
        while (await row.ReadAsync(token)) result.Add(Read(row));
        return result;
    }

    public async Task<Purchase> Create(CreateRequest input, CancellationToken token)
    {
        var id = Guid.NewGuid();
        await using var cmd = source.CreateCommand("INSERT INTO purchases(id,title,amount) VALUES($1,$2,$3) RETURNING id,title,amount,status,version");
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(input.Title.Trim());
        cmd.Parameters.AddWithValue(input.Amount);
        await using var row = await cmd.ExecuteReaderAsync(token);
        await row.ReadAsync(token);
        return Read(row);
    }

    public async Task<(Purchase? Purchase, string Error)> Move(Guid id, MoveRequest input, CancellationToken token)
    {
        await using var connection = await source.OpenConnectionAsync(token);
        await using var tx = await connection.BeginTransactionAsync(token);
        Purchase? current;
        await using (var select = new NpgsqlCommand("SELECT id,title,amount,status,version FROM purchases WHERE id=$1 FOR UPDATE", connection, tx))
        {
            select.Parameters.AddWithValue(id);
            await using var row = await select.ExecuteReaderAsync(token);
            current = await row.ReadAsync(token) ? Read(row) : null;
        }
        if (current is null) return (null, "missing");
        if (current.Version != input.Version) return (null, "stale");
        if (!Workflow.CanMove(current.Status, input.Target)) return (null, "transition");
        var next = current with { Status = input.Target, Version = current.Version + 1 };
        await using (var update = new NpgsqlCommand("UPDATE purchases SET status=$1,version=$2 WHERE id=$3", connection, tx))
        {
            update.Parameters.AddWithValue(next.Status);
            update.Parameters.AddWithValue(next.Version);
            update.Parameters.AddWithValue(id);
            await update.ExecuteNonQueryAsync(token);
        }
        await using (var audit = new NpgsqlCommand("INSERT INTO purchase_events(purchase_id,from_status,to_status,version) VALUES($1,$2,$3,$4)", connection, tx))
        {
            audit.Parameters.AddWithValue(id);
            audit.Parameters.AddWithValue(current.Status);
            audit.Parameters.AddWithValue(next.Status);
            audit.Parameters.AddWithValue(next.Version);
            await audit.ExecuteNonQueryAsync(token);
        }
        await tx.CommitAsync(token);
        return (next, "");
    }

    public async Task<List<AuditEvent>> History(Guid id, CancellationToken token)
    {
        await using var cmd = source.CreateCommand("SELECT from_status,to_status,version,occurred_at FROM purchase_events WHERE purchase_id=$1 ORDER BY version");
        cmd.Parameters.AddWithValue(id);
        await using var row = await cmd.ExecuteReaderAsync(token);
        var result = new List<AuditEvent>();
        while (await row.ReadAsync(token)) result.Add(new(row.GetString(0), row.GetString(1), row.GetInt32(2), row.GetDateTime(3)));
        return result;
    }
}
