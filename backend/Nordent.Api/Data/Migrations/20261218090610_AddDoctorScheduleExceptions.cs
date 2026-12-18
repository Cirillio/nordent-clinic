using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nordent.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDoctorScheduleExceptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DoctorScheduleExceptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LocalDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorScheduleExceptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DoctorScheduleExceptions_Doctors_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "Doctors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DoctorScheduleExceptionIntervals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExceptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartLocalTime = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    EndLocalTime = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    RoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorScheduleExceptionIntervals", x => x.Id);
                    table.CheckConstraint("CK_DoctorScheduleExceptionIntervals_TimeRange", "[EndLocalTime] > [StartLocalTime]");
                    table.ForeignKey(
                        name: "FK_DoctorScheduleExceptionIntervals_DoctorScheduleExceptions_ExceptionId",
                        column: x => x.ExceptionId,
                        principalTable: "DoctorScheduleExceptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DoctorScheduleExceptionIntervals_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorScheduleExceptionIntervals_ExceptionId_StartLocalTime",
                table: "DoctorScheduleExceptionIntervals",
                columns: new[] { "ExceptionId", "StartLocalTime" });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorScheduleExceptionIntervals_RoomId_StartLocalTime",
                table: "DoctorScheduleExceptionIntervals",
                columns: new[] { "RoomId", "StartLocalTime" });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorScheduleExceptions_DoctorId_LocalDate",
                table: "DoctorScheduleExceptions",
                columns: new[] { "DoctorId", "LocalDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DoctorScheduleExceptionIntervals");

            migrationBuilder.DropTable(
                name: "DoctorScheduleExceptions");
        }
    }
}
