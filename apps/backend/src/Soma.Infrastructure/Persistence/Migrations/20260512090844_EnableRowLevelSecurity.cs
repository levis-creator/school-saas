using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Soma.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnableRowLevelSecurity : Migration
    {
        // Tables whose rows are owned by a specific school. RLS is the final guard
        // when the EF tenant query filter and middleware are bypassed.
        private static readonly string[] TenantTables =
        {
            "school_memberships",
            "school_subscriptions",
            "refresh_tokens",
            "school_role_overrides",
            "user_permission_overrides",
        };

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var table in TenantTables)
            {
                migrationBuilder.Sql($@"
ALTER TABLE {table} ENABLE ROW LEVEL SECURITY;
ALTER TABLE {table} FORCE ROW LEVEL SECURITY;

CREATE POLICY {table}_tenant_select ON {table}
    FOR SELECT
    USING (school_id::text = current_setting('app.current_school_id', true));

CREATE POLICY {table}_tenant_modify ON {table}
    FOR ALL
    USING (school_id::text = current_setting('app.current_school_id', true))
    WITH CHECK (school_id::text = current_setting('app.current_school_id', true));
");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in TenantTables)
            {
                migrationBuilder.Sql($@"
DROP POLICY IF EXISTS {table}_tenant_select ON {table};
DROP POLICY IF EXISTS {table}_tenant_modify ON {table};
ALTER TABLE {table} NO FORCE ROW LEVEL SECURITY;
ALTER TABLE {table} DISABLE ROW LEVEL SECURITY;
");
            }
        }
    }
}
