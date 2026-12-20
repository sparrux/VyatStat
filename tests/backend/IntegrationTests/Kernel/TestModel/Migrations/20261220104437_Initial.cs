using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VyatStat.IntegrationTests.Kernel.TestModel.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "kernel_tests");

            migrationBuilder.CreateTable(
                name: "note_log",
                schema: "kernel_tests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    note_id = table.Column<Guid>(type: "uuid", nullable: false),
                    text = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_note_log", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "notes",
                schema: "kernel_tests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    details_color = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    edited_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notes", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "note_log",
                schema: "kernel_tests");

            migrationBuilder.DropTable(
                name: "notes",
                schema: "kernel_tests");
        }
    }
}
