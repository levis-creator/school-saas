using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Soma.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnableRlsForBillingInvoices : Migration
    {
        private const string Table = "billing_invoices";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($@"
ALTER TABLE {Table} ENABLE ROW LEVEL SECURITY;
ALTER TABLE {Table} FORCE ROW LEVEL SECURITY;

CREATE POLICY {Table}_tenant_select ON {Table}
    FOR SELECT
    USING (school_id::text = current_setting('app.current_school_id', true));

CREATE POLICY {Table}_tenant_modify ON {Table}
    FOR ALL
    USING (school_id::text = current_setting('app.current_school_id', true))
    WITH CHECK (school_id::text = current_setting('app.current_school_id', true));
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($@"
DROP POLICY IF EXISTS {Table}_tenant_select ON {Table};
DROP POLICY IF EXISTS {Table}_tenant_modify ON {Table};
ALTER TABLE {Table} NO FORCE ROW LEVEL SECURITY;
ALTER TABLE {Table} DISABLE ROW LEVEL SECURITY;
");
        }
    }
}
