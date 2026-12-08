using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nordent.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CreateDoctorWorkIntervals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DoctorWorkIntervals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorWorkIntervals", x => x.Id);
                    table.CheckConstraint("CK_DoctorWorkIntervals_TimeOrder", "[StartTime] < [EndTime]");
                    table.ForeignKey(
                        name: "FK_DoctorWorkIntervals_Doctors_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "Doctors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorWorkIntervals_DoctorId_Date_StartTime",
                table: "DoctorWorkIntervals",
                columns: new[] { "DoctorId", "Date", "StartTime" });
            migrationBuilder.Sql("""
                CREATE TRIGGER [dbo].[TR_DoctorWorkIntervals_NoOverlap]
                ON [dbo].[DoctorWorkIntervals]
                AFTER INSERT, UPDATE
                AS
                BEGIN
                    SET NOCOUNT ON;

                    -- Один writer на врача, в стабильном порядке для многорядных изменений.
                    DECLARE @DoctorId uniqueidentifier, @LockedId uniqueidentifier;
                    DECLARE doctors CURSOR LOCAL FAST_FORWARD FOR
                        SELECT DISTINCT DoctorId FROM inserted ORDER BY DoctorId;
                    OPEN doctors;
                    FETCH NEXT FROM doctors INTO @DoctorId;
                    WHILE @@FETCH_STATUS = 0
                    BEGIN
                        SELECT @LockedId = Id FROM dbo.Doctors WITH (UPDLOCK, HOLDLOCK) WHERE Id = @DoctorId;
                        FETCH NEXT FROM doctors INTO @DoctorId;
                    END;
                    CLOSE doctors;
                    DEALLOCATE doctors;

                    -- UPDLOCK/HOLDLOCK заставляет читать актуальные строки и защищает диапазон,
                    -- включая уровни изоляции с версионированием. Смежные интервалы допустимы.
                    IF EXISTS (
                        SELECT 1
                        FROM dbo.DoctorWorkIntervals AS a WITH (UPDLOCK, HOLDLOCK)
                        JOIN dbo.DoctorWorkIntervals AS b WITH (UPDLOCK, HOLDLOCK)
                          ON a.DoctorId = b.DoctorId AND a.[Date] = b.[Date] AND a.Id <> b.Id
                         AND a.StartTime < b.EndTime AND b.StartTime < a.EndTime
                        WHERE EXISTS (SELECT 1 FROM inserted AS i WHERE i.DoctorId = a.DoctorId AND i.[Date] = a.[Date])
                    )
                        THROW 50001, 'Doctor work intervals overlap.', 1;
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [dbo].[TR_DoctorWorkIntervals_NoOverlap];");
            migrationBuilder.DropTable(
                name: "DoctorWorkIntervals");
        }
    }
}
