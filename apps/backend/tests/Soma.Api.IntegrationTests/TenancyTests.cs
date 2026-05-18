using Microsoft.EntityFrameworkCore;
using Npgsql;
using Soma.Api.IntegrationTests.Fixtures;

namespace Soma.Api.IntegrationTests;

public sealed class TenancyTests : IClassFixture<SeededPostgresFixture>
{
    private readonly SeededPostgresFixture _pg;

    public TenancyTests(SeededPostgresFixture pg)
    {
        _pg = pg;
    }

    [Fact]
    public async Task EF_query_filter_returns_zero_rows_for_another_tenant()
    {
        var realSchoolId = _pg.SeededSchoolId;
        var otherSchoolId = Guid.CreateVersion7();

        await using var asReal = _pg.CreateAdminContext();
        var hasMembershipsForRealSchool = await asReal.SchoolMemberships
            .IgnoreQueryFilters()
            .AnyAsync(m => m.SchoolId == realSchoolId);
        Assert.True(hasMembershipsForRealSchool);

        await using var asOther = _pg.CreateAdminContextFor(otherSchoolId);
        var leakedRows = await asOther.SchoolMemberships.ToListAsync();

        Assert.Empty(leakedRows);
    }

    [Fact]
    public async Task EF_query_filter_returns_only_current_tenant_rows()
    {
        await using var ctx = _pg.CreateAdminContextFor(_pg.SeededSchoolId);

        var memberships = await ctx.SchoolMemberships.ToListAsync();

        Assert.NotEmpty(memberships);
        Assert.All(memberships, m => Assert.Equal(_pg.SeededSchoolId, m.SchoolId));
    }

    [Fact]
    public async Task EF_query_filter_excludes_soft_deleted_rows()
    {
        var schoolId = _pg.SeededSchoolId;

        await using (var admin = _pg.CreateAdminContext())
        {
            var m = await admin.SchoolMemberships
                .IgnoreQueryFilters()
                .FirstAsync(x => x.SchoolId == schoolId);
            m.DeletedAt = DateTimeOffset.UtcNow;
            await admin.SaveChangesAsync();
        }

        try
        {
            await using var ctx = _pg.CreateAdminContextFor(schoolId);
            var visible = await ctx.SchoolMemberships.ToListAsync();
            Assert.Empty(visible);
        }
        finally
        {
            await using var admin = _pg.CreateAdminContext();
            var m = await admin.SchoolMemberships
                .IgnoreQueryFilters()
                .FirstAsync(x => x.SchoolId == schoolId);
            m.DeletedAt = null;
            await admin.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task RLS_returns_zero_rows_when_session_var_is_not_set_for_app_role()
    {
        await using var conn = new NpgsqlConnection(_pg.AppConnectionString);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM school_memberships;";
        var count = (long)(await cmd.ExecuteScalarAsync())!;

        Assert.Equal(0, count);
    }

    [Fact]
    public async Task RLS_allows_rows_when_session_var_matches_owning_school()
    {
        var schoolId = _pg.SeededSchoolId;

        await using var conn = new NpgsqlConnection(_pg.AppConnectionString);
        await conn.OpenAsync();

        await using (var set = conn.CreateCommand())
        {
            set.CommandText = $"SELECT set_config('app.current_school_id', '{schoolId}', false);";
            await set.ExecuteNonQueryAsync();
        }

        await using var count = conn.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM school_memberships;";
        var result = (long)(await count.ExecuteScalarAsync())!;

        Assert.True(result > 0);
    }

    [Fact]
    public async Task App_role_context_with_interceptor_can_read_owning_tenant_rows()
    {
        // Full production setup: app role (RLS subject) + interceptor + tenant filter.
        await using var ctx = _pg.CreateAppContextFor(_pg.SeededSchoolId);

        var memberships = await ctx.SchoolMemberships.ToListAsync();

        Assert.NotEmpty(memberships);
    }

    [Fact]
    public async Task App_role_context_with_interceptor_cannot_read_other_tenant_rows()
    {
        var otherSchoolId = Guid.CreateVersion7();

        await using var ctx = _pg.CreateAppContextFor(otherSchoolId);

        var leakedRows = await ctx.SchoolMemberships.ToListAsync();

        Assert.Empty(leakedRows);
    }
}
