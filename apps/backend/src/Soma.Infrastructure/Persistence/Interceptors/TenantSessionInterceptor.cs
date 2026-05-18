using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using Soma.Common.Abstractions;

namespace Soma.Infrastructure.Persistence.Interceptors;

// Sets the `app.current_school_id` Postgres session variable as soon as the
// EF Core connection is opened. RLS policies then read this value via
// `current_setting('app.current_school_id', true)` to allow or deny rows.
//
// We use plain `SET` (not `SET LOCAL`) because EF does not wrap every query
// in a transaction; Npgsql's connection pool clears session state when the
// connection returns to the pool, so values do not leak across requests.
public sealed class TenantSessionInterceptor : DbConnectionInterceptor
{
    private readonly ICurrentSchool _currentSchool;

    public TenantSessionInterceptor(ICurrentSchool currentSchool)
    {
        _currentSchool = currentSchool;
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        if (connection is not NpgsqlConnection)
        {
            return;
        }

        var value = _currentSchool.IsResolved ? _currentSchool.Id.ToString() : string.Empty;

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT set_config('app.current_school_id', @v, false);";
        var p = cmd.CreateParameter();
        p.ParameterName = "@v";
        p.Value = value;
        cmd.Parameters.Add(p);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        if (connection is not NpgsqlConnection)
        {
            return;
        }

        var value = _currentSchool.IsResolved ? _currentSchool.Id.ToString() : string.Empty;

        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT set_config('app.current_school_id', @v, false);";
        var p = cmd.CreateParameter();
        p.ParameterName = "@v";
        p.Value = value;
        cmd.Parameters.Add(p);
        cmd.ExecuteNonQuery();
    }
}
