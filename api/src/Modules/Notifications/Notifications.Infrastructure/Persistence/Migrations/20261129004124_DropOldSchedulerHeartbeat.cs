using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Notifications.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Drops <c>notifications.scheduler_heartbeat</c>, the <c>int</c>-keyed table that <c>SchedulerHeartbeatTypedId</c>
    /// replaced with <c>scheduler_heartbeats</c> (ADR-0051). The release that used it is gone, so nothing reads it now.
    /// The model does not change.
    /// </summary>
    public partial class DropOldSchedulerHeartbeat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS notifications.scheduler_heartbeat;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "scheduler_heartbeat",
                schema: "notifications",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    last_tick_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_scheduler_heartbeat", x => x.id);
                });

            migrationBuilder.Sql(
                """
                INSERT INTO notifications.scheduler_heartbeat (id, last_tick_at_utc)
                SELECT 1, (SELECT last_tick_at_utc FROM notifications.scheduler_heartbeats LIMIT 1);
                """);
        }
    }
}
