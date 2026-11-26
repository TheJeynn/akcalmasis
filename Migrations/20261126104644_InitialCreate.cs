using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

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
                    IsOccupied = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsBreak = table.Column<bool>(type: "INTEGER", nullable: false),
                    PendingLockCommand = table.Column<bool>(type: "INTEGER", nullable: false),
                    CardUid = table.Column<string>(type: "TEXT", nullable: true),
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Desks");
        }
    }
}
