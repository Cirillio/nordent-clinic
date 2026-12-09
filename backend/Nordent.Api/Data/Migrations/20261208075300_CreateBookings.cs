using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nordent.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CreateBookings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Bookings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PatientName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PatientPhone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bookings", x => x.Id);
                    table.CheckConstraint("CK_Bookings_Status", "[Status] IN (2, 3)");
                    table.CheckConstraint("CK_Bookings_TimeOrder", "[StartAtUtc] < [EndAtUtc]");
                    table.CheckConstraint("CK_Bookings_Utc", "DATEPART(TZOFFSET, [StartAtUtc]) = 0 AND DATEPART(TZOFFSET, [EndAtUtc]) = 0");
                    table.ForeignKey(
                        name: "FK_Bookings_Doctors_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "Doctors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Bookings_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_DoctorId_StartAtUtc_EndAtUtc",
                table: "Bookings",
                columns: new[] { "DoctorId", "StartAtUtc", "EndAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_ServiceId",
                table: "Bookings",
                column: "ServiceId");

            // Сериализуем проверку подтверждённых записей на уровне врача; при конкуренции
            // SQL Server может выбрать одну транзакцию жертвой deadlock.
            migrationBuilder.Sql("""
                CREATE TRIGGER [dbo].[TR_Bookings_NoOverlap]
                ON [dbo].[Bookings]
                AFTER INSERT, UPDATE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    DECLARE @DoctorId uniqueidentifier, @LockedId uniqueidentifier;
                    DECLARE doctors CURSOR LOCAL FAST_FORWARD FOR
                        SELECT DISTINCT DoctorId FROM inserted WHERE Status = 2 ORDER BY DoctorId;
                    OPEN doctors;
                    FETCH NEXT FROM doctors INTO @DoctorId;
                    WHILE @@FETCH_STATUS = 0
                    BEGIN
                        SELECT @LockedId = Id FROM dbo.Doctors WITH (UPDLOCK, HOLDLOCK) WHERE Id = @DoctorId;
                        FETCH NEXT FROM doctors INTO @DoctorId;
                    END;
                    CLOSE doctors;
                    DEALLOCATE doctors;

                    IF EXISTS (
                        SELECT 1
                        FROM inserted AS i
                        JOIN dbo.Bookings AS b WITH (UPDLOCK, HOLDLOCK)
                          ON b.DoctorId = i.DoctorId AND b.Id <> i.Id
                         AND b.Status = 2 AND i.Status = 2
                         AND b.StartAtUtc < i.EndAtUtc AND i.StartAtUtc < b.EndAtUtc
                    )
                        THROW 50002, 'Doctor bookings overlap.', 1;
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [dbo].[TR_Bookings_NoOverlap];");
            migrationBuilder.DropTable(
                name: "Bookings");
        }
    }
}
