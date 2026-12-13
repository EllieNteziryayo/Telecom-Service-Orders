using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TelecomServiceOrders.Api.Migrations
{
    /// <inheritdoc />
    public partial class PreventOverlappingAppointments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE EXTENSION IF NOT EXISTS btree_gist;

                ALTER TABLE "Appointments"
                ADD CONSTRAINT "EX_Appointments_Technician_Time"
                EXCLUDE USING gist
                (
                    "TechnicianId" WITH =,
                    tstzrange("StartTime", "EndTime", '[)') WITH &&
                )
                WHERE (NOT "IsCancelled");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "Appointments"
                DROP CONSTRAINT "EX_Appointments_Technician_Time";
                """);
        }
    }
}