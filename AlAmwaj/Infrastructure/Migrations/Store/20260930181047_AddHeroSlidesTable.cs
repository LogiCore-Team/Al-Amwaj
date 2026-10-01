using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AlAmwaj.Infrastructure.Migrations.Store
{
    /// <inheritdoc />
    public partial class AddHeroSlidesTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "heroslides",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    storesettingsid = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    pilltext = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    pillpulsecolor = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    titlewhite = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    titleaccent = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    titleaccentcolor = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    ctatext = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ctahref = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    imageurl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    isactive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    displayorder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("heroslides_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_heroslides_storesettings",
                        column: x => x.storesettingsid,
                        principalTable: "storesettings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_heroslides_storesettingsid_displayorder",
                table: "heroslides",
                columns: new[] { "storesettingsid", "displayorder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "heroslides");
        }
    }
}
