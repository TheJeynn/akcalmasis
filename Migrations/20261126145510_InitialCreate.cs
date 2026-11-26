using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AKÇALMASİS.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Desks",
                columns: table => new
                {
                    DeskId = table.Column<string>(type: "TEXT", nullable: false),
                    DeskName = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    IsOccupied = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsBreak = table.Column<bool>(type: "INTEGER", nullable: false),
                    AccessGranted = table.Column<bool>(type: "INTEGER", nullable: false),
                    PendingLockCommand = table.Column<bool>(type: "INTEGER", nullable: true),
                    CardUid = table.Column<string>(type: "TEXT", nullable: true),
                    ReservedBy = table.Column<string>(type: "TEXT", nullable: true),
                    ReservationEnd = table.Column<DateTime>(type: "TEXT", nullable: true),
                    WifiSsid = table.Column<string>(type: "TEXT", nullable: true),
                    WifiPassword = table.Column<string>(type: "TEXT", nullable: true),
                    Temperature = table.Column<double>(type: "REAL", nullable: false),
                    DistanceCm = table.Column<int>(type: "INTEGER", nullable: false),
                    Motion = table.Column<bool>(type: "INTEGER", nullable: false),
                    OccupiedSince = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastSeen = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Desks", x => x.DeskId);
                });

            migrationBuilder.CreateTable(
                name: "TelemetryLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DeskId = table.Column<string>(type: "TEXT", nullable: false),
                    Temperature = table.Column<double>(type: "REAL", nullable: false),
                    IsOccupied = table.Column<bool>(type: "INTEGER", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TelemetryLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FullName = table.Column<string>(type: "TEXT", nullable: false),
                    StudentNumber = table.Column<string>(type: "TEXT", nullable: false),
                    CardUid = table.Column<string>(type: "TEXT", nullable: false),
                    PersonalWifiPassword = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Reservations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DeskId = table.Column<string>(type: "TEXT", nullable: false),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    StartTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reservations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reservations_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Desks",
                columns: new[] { "DeskId", "AccessGranted", "CardUid", "DeskName", "DistanceCm", "IsBreak", "IsOccupied", "LastSeen", "Motion", "OccupiedSince", "PendingLockCommand", "ReservationEnd", "ReservedBy", "Status", "Temperature", "WifiPassword", "WifiSsid" },
                values: new object[,]
                {
                    { "MASA-01", false, null, "Çalışma Masası 1", 0, false, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), false, null, null, null, null, "AVAILABLE", 0.0, null, null },
                    { "MASA-02", false, null, "Çalışma Masası 2", 0, false, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), false, null, null, null, null, "AVAILABLE", 0.0, null, null }
                });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "CardUid", "FullName", "PersonalWifiPassword", "StudentNumber" },
                values: new object[,]
                {
                    { 1, "A3F9120B", "Burak Kahveci", "masa2026", "b241210374" },
                    { 2, "B4E8231C", "Zeynep Kaya", "masa2026", "b241210999" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_UserId",
                table: "Reservations",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_CardUid",
                table: "Users",
                column: "CardUid",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Desks");

            migrationBuilder.DropTable(
                name: "Reservations");

            migrationBuilder.DropTable(
                name: "TelemetryLogs");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
