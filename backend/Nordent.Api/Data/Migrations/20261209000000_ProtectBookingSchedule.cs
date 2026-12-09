using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Nordent.Api.Data;

#nullable disable

namespace Nordent.Api.Data.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261209000000_ProtectBookingSchedule")]
public partial class ProtectBookingSchedule : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            -- Keep both tables stable throughout migration validation and trigger replacement.
            SELECT COUNT_BIG(*) FROM dbo.Doctors WITH (TABLOCKX, HOLDLOCK);
            SELECT COUNT_BIG(*) FROM dbo.DoctorWorkIntervals WITH (TABLOCKX, HOLDLOCK);
            SELECT COUNT_BIG(*) FROM dbo.Bookings WITH (TABLOCKX, HOLDLOCK);
            IF EXISTS (SELECT 1 FROM dbo.Bookings AS b WHERE b.Status = 2 AND NOT EXISTS (
                        SELECT 1 FROM dbo.DoctorWorkIntervals AS w WITH (UPDLOCK, HOLDLOCK)
                        WHERE w.DoctorId = b.DoctorId
                          AND b.StartAtUtc >= (DATETIME2FROMPARTS(YEAR(w.[Date]), MONTH(w.[Date]), DAY(w.[Date]), DATEPART(HOUR, w.[StartTime]), DATEPART(MINUTE, w.[StartTime]), DATEPART(SECOND, w.[StartTime]), DATEPART(NANOSECOND, w.[StartTime]) / 100, 7) AT TIME ZONE 'N. Central Asia Standard Time' AT TIME ZONE 'UTC')
                          AND b.EndAtUtc <= (DATETIME2FROMPARTS(YEAR(w.[Date]), MONTH(w.[Date]), DAY(w.[Date]), DATEPART(HOUR, w.[EndTime]), DATEPART(MINUTE, w.[EndTime]), DATEPART(SECOND, w.[EndTime]), DATEPART(NANOSECOND, w.[EndTime]) / 100, 7) AT TIME ZONE 'N. Central Asia Standard Time' AT TIME ZONE 'UTC')
                    ))
                THROW 50003, 'Confirmed booking is outside doctor work intervals.', 1;
            """);
        migrationBuilder.Sql("""
            CREATE OR ALTER TRIGGER dbo.TR_Bookings_NoOverlap ON dbo.Bookings AFTER INSERT, UPDATE AS
            BEGIN
                SET NOCOUNT ON;
                DECLARE @DoctorId uniqueidentifier, @LockedId uniqueidentifier;
                DECLARE doctors CURSOR LOCAL FAST_FORWARD FOR
                    SELECT DoctorId FROM inserted UNION SELECT DoctorId FROM deleted ORDER BY DoctorId;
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
                    SELECT 1 FROM inserted AS i
                    JOIN dbo.Bookings AS b WITH (UPDLOCK, HOLDLOCK)
                      ON b.DoctorId = i.DoctorId AND b.Id <> i.Id AND b.Status = 2 AND i.Status = 2
                     AND b.StartAtUtc < i.EndAtUtc AND i.StartAtUtc < b.EndAtUtc)
                    THROW 50002, 'Doctor bookings overlap.', 1;
                IF EXISTS (
                    SELECT 1 FROM dbo.Bookings AS b WITH (UPDLOCK, HOLDLOCK)
                    JOIN inserted AS i ON i.Id = b.Id
                    WHERE b.Status = 2 AND NOT EXISTS (
                        SELECT 1 FROM dbo.DoctorWorkIntervals AS w WITH (UPDLOCK, HOLDLOCK)
                        WHERE w.DoctorId = b.DoctorId
                          AND b.StartAtUtc >= (DATETIME2FROMPARTS(YEAR(w.[Date]), MONTH(w.[Date]), DAY(w.[Date]), DATEPART(HOUR, w.[StartTime]), DATEPART(MINUTE, w.[StartTime]), DATEPART(SECOND, w.[StartTime]), DATEPART(NANOSECOND, w.[StartTime]) / 100, 7) AT TIME ZONE 'N. Central Asia Standard Time' AT TIME ZONE 'UTC')
                          AND b.EndAtUtc <= (DATETIME2FROMPARTS(YEAR(w.[Date]), MONTH(w.[Date]), DAY(w.[Date]), DATEPART(HOUR, w.[EndTime]), DATEPART(MINUTE, w.[EndTime]), DATEPART(SECOND, w.[EndTime]), DATEPART(NANOSECOND, w.[EndTime]) / 100, 7) AT TIME ZONE 'N. Central Asia Standard Time' AT TIME ZONE 'UTC')
                    ))
                    THROW 50003, 'Confirmed booking is outside doctor work intervals.', 1;
            END;
            """);
        migrationBuilder.Sql("""
            CREATE OR ALTER TRIGGER dbo.TR_DoctorWorkIntervals_NoOverlap ON dbo.DoctorWorkIntervals AFTER INSERT, UPDATE, DELETE AS
            BEGIN
                SET NOCOUNT ON;
                DECLARE @DoctorId uniqueidentifier, @LockedId uniqueidentifier;
                DECLARE doctors CURSOR LOCAL FAST_FORWARD FOR
                    SELECT DoctorId FROM inserted UNION SELECT DoctorId FROM deleted ORDER BY DoctorId;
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
                    SELECT 1 FROM dbo.DoctorWorkIntervals AS a WITH (UPDLOCK, HOLDLOCK)
                    JOIN dbo.DoctorWorkIntervals AS b WITH (UPDLOCK, HOLDLOCK)
                      ON a.DoctorId = b.DoctorId AND a.[Date] = b.[Date] AND a.Id <> b.Id
                     AND a.StartTime < b.EndTime AND b.StartTime < a.EndTime
                    WHERE EXISTS (SELECT 1 FROM inserted AS i WHERE i.DoctorId = a.DoctorId AND i.[Date] = a.[Date]))
                    THROW 50001, 'Doctor work intervals overlap.', 1;
                IF EXISTS (
                    SELECT 1 FROM dbo.Bookings AS b WITH (UPDLOCK, HOLDLOCK)
                    WHERE b.Status = 2 AND b.DoctorId IN (SELECT DoctorId FROM inserted UNION SELECT DoctorId FROM deleted)
                      AND NOT EXISTS (
                        SELECT 1 FROM dbo.DoctorWorkIntervals AS w WITH (UPDLOCK, HOLDLOCK)
                        WHERE w.DoctorId = b.DoctorId
                          AND b.StartAtUtc >= (DATETIME2FROMPARTS(YEAR(w.[Date]), MONTH(w.[Date]), DAY(w.[Date]), DATEPART(HOUR, w.[StartTime]), DATEPART(MINUTE, w.[StartTime]), DATEPART(SECOND, w.[StartTime]), DATEPART(NANOSECOND, w.[StartTime]) / 100, 7) AT TIME ZONE 'N. Central Asia Standard Time' AT TIME ZONE 'UTC')
                          AND b.EndAtUtc <= (DATETIME2FROMPARTS(YEAR(w.[Date]), MONTH(w.[Date]), DAY(w.[Date]), DATEPART(HOUR, w.[EndTime]), DATEPART(MINUTE, w.[EndTime]), DATEPART(SECOND, w.[EndTime]), DATEPART(NANOSECOND, w.[EndTime]) / 100, 7) AT TIME ZONE 'N. Central Asia Standard Time' AT TIME ZONE 'UTC')
                    ))
                    THROW 50003, 'Confirmed booking is outside doctor work intervals.', 1;
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE OR ALTER TRIGGER [dbo].[TR_Bookings_NoOverlap]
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
        migrationBuilder.Sql("""
            CREATE OR ALTER TRIGGER [dbo].[TR_DoctorWorkIntervals_NoOverlap]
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
}
