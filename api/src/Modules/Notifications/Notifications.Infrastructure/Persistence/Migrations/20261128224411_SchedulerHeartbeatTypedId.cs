using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Notifications.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// The heartbeat gets a typed <c>uuid</c> id (ADR 0048) in a new table, <c>scheduler_heartbeats</c>, which starts
    /// with the last tick of the old one. The old <c>scheduler_heartbeat</c> stays untouched, so the previous release
    /// keeps working while the deploy runs (add first, remove later); a later migration drops it.
    /// </summary>
    public partial class SchedulerHeartbeatTypedId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "scheduler_heartbeats",
                schema: "notifications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    last_tick_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_scheduler_heartbeats", x => x.id);
                });

            migrationBuilder.Sql(
                """
                INSERT INTO notifications.scheduler_heartbeats (id, last_tick_at_utc)
                SELECT '5b0e3c8a-2f6d-4e1b-9c47-8a3d1f6e2b90'::uuid,
                       (SELECT last_tick_at_utc FROM notifications.scheduler_heartbeat WHERE id = 1);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "scheduler_heartbeats",
                schema: "notifications");
        }
    }
}
