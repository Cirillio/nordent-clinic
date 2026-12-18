using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nordent.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDoctorWeeklySchedules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DoctorScheduleVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorScheduleVersions", x => x.Id);
                    table.CheckConstraint("CK_DoctorScheduleVersions_ValidPeriod", "[ValidTo] IS NULL OR [ValidTo] > [ValidFrom]");
                    table.ForeignKey(
                        name: "FK_DoctorScheduleVersions_Doctors_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "Doctors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DoctorWeeklySchedules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ScheduleVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DayOfWeek = table.Column<byte>(type: "tinyint", nullable: false),
                    StartLocalTime = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    EndLocalTime = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    RoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorWeeklySchedules", x => x.Id);
                    table.CheckConstraint("CK_DoctorWeeklySchedules_DayOfWeek", "[DayOfWeek] >= 1 AND [DayOfWeek] <= 7");
                    table.CheckConstraint("CK_DoctorWeeklySchedules_TimeRange", "[EndLocalTime] > [StartLocalTime]");
                    table.ForeignKey(
                        name: "FK_DoctorWeeklySchedules_DoctorScheduleVersions_ScheduleVersionId",
                        column: x => x.ScheduleVersionId,
                        principalTable: "DoctorScheduleVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DoctorWeeklySchedules_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorScheduleVersions_DoctorId_ValidFrom",
                table: "DoctorScheduleVersions",
                columns: new[] { "DoctorId", "ValidFrom" });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorWeeklySchedules_RoomId_DayOfWeek_StartLocalTime",
                table: "DoctorWeeklySchedules",
                columns: new[] { "RoomId", "DayOfWeek", "StartLocalTime" });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorWeeklySchedules_ScheduleVersionId_DayOfWeek_StartLocalTime",
                table: "DoctorWeeklySchedules",
                columns: new[] { "ScheduleVersionId", "DayOfWeek", "StartLocalTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DoctorWeeklySchedules");

            migrationBuilder.DropTable(
                name: "DoctorScheduleVersions");
        }
    }
}
