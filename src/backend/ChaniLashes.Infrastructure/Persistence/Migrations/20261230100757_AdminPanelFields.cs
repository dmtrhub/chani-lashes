using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChaniLashes.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdminPanelFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DisplayOrder",
                table: "services",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                UPDATE services
                SET "DisplayOrder" = ranked.ordinal
                FROM (
                    SELECT "Id", ROW_NUMBER() OVER (ORDER BY "PriceRsd", "Name")::integer - 1 AS ordinal
                    FROM services
                ) AS ranked
                WHERE services."Id" = ranked."Id";
                """);

            migrationBuilder.AddColumn<string>(
                name: "InternalComment",
                table: "appointments",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DisplayOrder",
                table: "services");

            migrationBuilder.DropColumn(
                name: "InternalComment",
                table: "appointments");
        }
    }
}
