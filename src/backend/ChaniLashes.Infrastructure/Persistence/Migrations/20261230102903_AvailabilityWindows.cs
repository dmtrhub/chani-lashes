using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChaniLashes.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AvailabilityWindows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "availability_windows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    Note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_availability_windows", x => x.Id);
                    table.CheckConstraint("ck_availability_windows_valid_range", "\"EndTime\" > \"StartTime\"");
                });

            migrationBuilder.CreateIndex(
                name: "ix_availability_windows_date_start_time",
                table: "availability_windows",
                columns: new[] { "Date", "StartTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "availability_windows");
        }
    }
}
