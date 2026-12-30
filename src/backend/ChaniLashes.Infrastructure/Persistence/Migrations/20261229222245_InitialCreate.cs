using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChaniLashes.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "services",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Slug = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    DurationMinutes = table.Column<int>(type: "integer", nullable: false),
                    BufferMinutes = table.Column<int>(type: "integer", nullable: false),
                    PriceRsd = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_services", x => x.Id);
                    table.CheckConstraint("ck_services_buffer_non_negative", "\"BufferMinutes\" >= 0");
                    table.CheckConstraint("ck_services_duration_positive", "\"DurationMinutes\" > 0");
                    table.CheckConstraint("ck_services_price_non_negative", "\"PriceRsd\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "time_off_exceptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StartAtUtc = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    EndAtUtc = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    Reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_time_off_exceptions", x => x.Id);
                    table.CheckConstraint("ck_time_off_exceptions_valid_range", "\"EndAtUtc\" > \"StartAtUtc\"");
                });

            migrationBuilder.CreateTable(
                name: "working_hours",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DayOfWeek = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    IsClosed = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_working_hours", x => x.Id);
                    table.CheckConstraint("ck_working_hours_valid_range", "\"IsClosed\" = TRUE OR \"EndTime\" > \"StartTime\"");
                });

            migrationBuilder.CreateTable(
                name: "appointments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientFullName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ClientPhone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ClientEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    StartAtUtc = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    EndAtUtc = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CancellationTokenHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ReminderSentAtUtc = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appointments", x => x.Id);
                    table.CheckConstraint("ck_appointments_valid_range", "\"EndAtUtc\" > \"StartAtUtc\"");
                    table.ForeignKey(
                        name: "FK_appointments_services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_appointments_cancellation_token_hash",
                table: "appointments",
                column: "CancellationTokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_appointments_pending_reminders",
                table: "appointments",
                column: "StartAtUtc",
                filter: "\"Status\" = 'Confirmed' AND \"ReminderSentAtUtc\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_appointments_ServiceId",
                table: "appointments",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "ix_appointments_status_range",
                table: "appointments",
                columns: new[] { "Status", "StartAtUtc", "EndAtUtc" });

            migrationBuilder.CreateIndex(
                name: "ix_services_is_active",
                table: "services",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "ix_services_slug",
                table: "services",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_time_off_exceptions_range",
                table: "time_off_exceptions",
                columns: new[] { "StartAtUtc", "EndAtUtc" });

            migrationBuilder.CreateIndex(
                name: "ix_working_hours_day_of_week",
                table: "working_hours",
                column: "DayOfWeek",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "appointments");

            migrationBuilder.DropTable(
                name: "time_off_exceptions");

            migrationBuilder.DropTable(
                name: "working_hours");

            migrationBuilder.DropTable(
                name: "services");
        }
    }
}
