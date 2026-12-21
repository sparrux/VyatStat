using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VyatStat.Events.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "events");

            migrationBuilder.CreateTable(
                name: "events",
                schema: "events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    privacy = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    registration_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    registration_policy = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    ends_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    starts_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    time_zone_id = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_events", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "event_actors",
                schema: "events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    joined_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    event_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_event_actors", x => x.id);
                    table.ForeignKey(
                        name: "fk_event_actors_events_event_id",
                        column: x => x.event_id,
                        principalSchema: "events",
                        principalTable: "events",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "event_roles",
                schema: "events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    kind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    can_add_actors = table.Column<bool>(type: "boolean", nullable: false),
                    can_assign_roles = table.Column<bool>(type: "boolean", nullable: false),
                    can_cancel = table.Column<bool>(type: "boolean", nullable: false),
                    can_change_registration_status = table.Column<bool>(type: "boolean", nullable: false),
                    can_edit_info = table.Column<bool>(type: "boolean", nullable: false),
                    can_manage_registrations = table.Column<bool>(type: "boolean", nullable: false),
                    can_manage_roles = table.Column<bool>(type: "boolean", nullable: false),
                    can_publish = table.Column<bool>(type: "boolean", nullable: false),
                    can_remove_actors = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_event_roles", x => x.id);
                    table.ForeignKey(
                        name: "fk_event_roles_events_event_id",
                        column: x => x.event_id,
                        principalSchema: "events",
                        principalTable: "events",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "event_actor_roles",
                schema: "events",
                columns: table => new
                {
                    actor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_event_actor_roles", x => new { x.actor_id, x.role_id });
                    table.ForeignKey(
                        name: "fk_event_actor_roles_event_actors_actor_id",
                        column: x => x.actor_id,
                        principalSchema: "events",
                        principalTable: "event_actors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_event_actor_roles_event_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "events",
                        principalTable: "event_roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_event_actor_roles_role_id",
                schema: "events",
                table: "event_actor_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ix_event_actors_event_id_user_id",
                schema: "events",
                table: "event_actors",
                columns: new[] { "event_id", "user_id" },
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_event_roles_event_id",
                schema: "events",
                table: "event_roles",
                column: "event_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "event_actor_roles",
                schema: "events");

            migrationBuilder.DropTable(
                name: "event_actors",
                schema: "events");

            migrationBuilder.DropTable(
                name: "event_roles",
                schema: "events");

            migrationBuilder.DropTable(
                name: "events",
                schema: "events");
        }
    }
}
