using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BackEnd.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyIdToDailyAggregatedAndScenario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CompanyId",
                table: "Scenarios",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CompanyId",
                table: "DailyAggregatedTransactions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyAggregatedTransactions_CompanyId_Date",
                table: "DailyAggregatedTransactions",
                columns: new[] { "CompanyId", "Date" });

            // Backfill: existing (pre-tenant) global aggregate rows were the template company's
            // data — assign them to company 789 so they are not orphaned. Per-company aggregates
            // for other existing companies are rebuilt from their transactions at startup
            // (DatabaseSeeder) via IAggregationHelper.
            migrationBuilder.Sql(
                "UPDATE DailyAggregatedTransactions SET CompanyId = 789 WHERE CompanyId IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DailyAggregatedTransactions_CompanyId_Date",
                table: "DailyAggregatedTransactions");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Scenarios");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "DailyAggregatedTransactions");
        }
    }
}
