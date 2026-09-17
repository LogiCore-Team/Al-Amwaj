using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlAmwaj.Migrations
{
    /// <inheritdoc />
    public partial class AddPartialUniqueIndexToSalesDays : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ux_sales_days_created_by_open",
                table: "sales_days",
                columns: new[] { "created_by", "status" },
                unique: true,
                filter: "status = 'Open'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_sales_days_created_by_open",
                table: "sales_days");
        }
    }
}
