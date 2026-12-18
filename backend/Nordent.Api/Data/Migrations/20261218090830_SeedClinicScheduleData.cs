using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nordent.Api.Data.Migrations
{
    // Заполняет начальные учебные данные клиники: 4 кабинета, 5 врачей, нормативы и базовый недельный график.
    public partial class SeedClinicScheduleData : Migration
    {
        private static readonly Guid ServiceDiagnostics = new("11111111-1111-1111-1111-111111111101");
        private static readonly Guid ServiceVeneers = new("11111111-1111-1111-1111-111111111102");
        private static readonly Guid ServiceImplants = new("11111111-1111-1111-1111-111111111103");
        private static readonly Guid ServiceAligners = new("11111111-1111-1111-1111-111111111104");
        private static readonly Guid ServiceMicroscope = new("11111111-1111-1111-1111-111111111105");
        private static readonly Guid ServiceHygiene = new("11111111-1111-1111-1111-111111111106");

        private static readonly Guid Room1 = new("22222222-2222-2222-2222-222222222201");
        private static readonly Guid Room2 = new("22222222-2222-2222-2222-222222222202");
        private static readonly Guid Room3 = new("22222222-2222-2222-2222-222222222203");
        private static readonly Guid Room4 = new("22222222-2222-2222-2222-222222222204");

        private static readonly Guid DoctorKovalev = new("33333333-3333-3333-3333-333333333301");
        private static readonly Guid DoctorMorozov = new("33333333-3333-3333-3333-333333333302");
        private static readonly Guid DoctorSokolova = new("33333333-3333-3333-3333-333333333303");
        private static readonly Guid DoctorVolkova = new("33333333-3333-3333-3333-333333333304");
        private static readonly Guid DoctorLebedeva = new("33333333-3333-3333-3333-333333333305");

        private static readonly Guid VersionKovalev = new("44444444-4444-4444-4444-444444444401");
        private static readonly Guid VersionMorozov = new("44444444-4444-4444-4444-444444444402");
        private static readonly Guid VersionSokolova = new("44444444-4444-4444-4444-444444444403");
        private static readonly Guid VersionVolkova = new("44444444-4444-4444-4444-444444444404");
        private static readonly Guid VersionLebedeva = new("44444444-4444-4444-4444-444444444405");

        private static readonly (Guid Id, Guid VersionId, byte Day, TimeOnly Start, TimeOnly End, Guid RoomId)[] WeeklySeed = BuildWeeklySeed();

        private static (Guid Id, Guid VersionId, byte Day, TimeOnly Start, TimeOnly End, Guid RoomId)[] BuildWeeklySeed()
        {
            var rows = new System.Collections.Generic.List<(Guid, Guid, byte, TimeOnly, TimeOnly, Guid)>();
            var seq = 1;

            void AddDays(Guid versionId, Guid roomId, params byte[] days)
            {
                foreach (var day in days)
                {
                    rows.Add((new Guid($"55555555-5555-5555-5555-{seq++:D12}"), versionId, day, new TimeOnly(9, 0), new TimeOnly(13, 0), roomId));
                    rows.Add((new Guid($"55555555-5555-5555-5555-{seq++:D12}"), versionId, day, new TimeOnly(14, 0), new TimeOnly(18, 0), roomId));
                }
            }

            // Распределение по 4 одноместным кабинетам без пересечений:
            // Кабинет №1: Ковалёв (Пн–Пт)
            // Кабинет №2: Морозов (Пн, Ср, Пт) + Волкова (Вт, Чт, Сб)
            // Кабинет №3: Соколова (Пн–Пт)
            // Кабинет №4: Лебедева (Пн–Сб)
            AddDays(VersionKovalev, Room1, 1, 2, 3, 4, 5);
            AddDays(VersionMorozov, Room2, 1, 3, 5);
            AddDays(VersionVolkova, Room2, 2, 4, 6);
            AddDays(VersionSokolova, Room3, 1, 2, 3, 4, 5);
            AddDays(VersionLebedeva, Room4, 1, 2, 3, 4, 5, 6);

            return rows.ToArray();
        }

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Rooms",
                columns: new[] { "Id", "Name", "IsActive" },
                values: new object[,]
                {
                    { Room1, "Кабинет №1", true },
                    { Room2, "Кабинет №2", true },
                    { Room3, "Кабинет №3", true },
                    { Room4, "Кабинет №4", true }
                });

            migrationBuilder.InsertData(
                table: "Doctors",
                columns: new[] { "Id", "FullName", "Specialty", "IsActive" },
                values: new object[,]
                {
                    { DoctorKovalev, "Ковалёв Алексей Сергеевич", "Главврач, ортопед-эстетист", true },
                    { DoctorMorozov, "Морозов Дмитрий Игоревич", "Хирург-имплантолог", true },
                    { DoctorSokolova, "Соколова Елена Викторовна", "Терапевт-эндодонтист", true },
                    { DoctorVolkova, "Волкова Анна Павловна", "Ортодонт", true },
                    { DoctorLebedeva, "Лебедева Мария Андреевна", "Гигиенист", true }
                });

            migrationBuilder.InsertData(
                table: "DoctorServices",
                columns: new[] { "DoctorId", "ServiceId", "DurationMinutes" },
                values: new object[,]
                {
                    { DoctorKovalev, ServiceDiagnostics, 60 },
                    { DoctorKovalev, ServiceVeneers, 90 },
                    { DoctorMorozov, ServiceDiagnostics, 60 },
                    { DoctorMorozov, ServiceImplants, 90 },
                    { DoctorSokolova, ServiceDiagnostics, 60 },
                    { DoctorSokolova, ServiceMicroscope, 60 },
                    { DoctorVolkova, ServiceDiagnostics, 45 },
                    { DoctorVolkova, ServiceAligners, 45 },
                    { DoctorLebedeva, ServiceHygiene, 45 }
                });

            var validFrom = new DateOnly(2026, 12, 1);
            migrationBuilder.InsertData(
                table: "DoctorScheduleVersions",
                columns: new[] { "Id", "DoctorId", "ValidFrom", "ValidTo" },
                values: new object[,]
                {
                    { VersionKovalev, DoctorKovalev, validFrom, null },
                    { VersionMorozov, DoctorMorozov, validFrom, null },
                    { VersionSokolova, DoctorSokolova, validFrom, null },
                    { VersionVolkova, DoctorVolkova, validFrom, null },
                    { VersionLebedeva, DoctorLebedeva, validFrom, null }
                });

            var weeklyValues = new object[WeeklySeed.Length, 6];
            for (var i = 0; i < WeeklySeed.Length; i++)
            {
                weeklyValues[i, 0] = WeeklySeed[i].Id;
                weeklyValues[i, 1] = WeeklySeed[i].VersionId;
                weeklyValues[i, 2] = WeeklySeed[i].Day;
                weeklyValues[i, 3] = WeeklySeed[i].Start;
                weeklyValues[i, 4] = WeeklySeed[i].End;
                weeklyValues[i, 5] = WeeklySeed[i].RoomId;
            }

            migrationBuilder.InsertData(
                table: "DoctorWeeklySchedules",
                columns: new[] { "Id", "ScheduleVersionId", "DayOfWeek", "StartLocalTime", "EndLocalTime", "RoomId" },
                values: weeklyValues);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var row in WeeklySeed)
            {
                migrationBuilder.DeleteData(table: "DoctorWeeklySchedules", keyColumn: "Id", keyValue: row.Id);
            }

            foreach (var versionId in new[] { VersionKovalev, VersionMorozov, VersionSokolova, VersionVolkova, VersionLebedeva })
            {
                migrationBuilder.DeleteData(table: "DoctorScheduleVersions", keyColumn: "Id", keyValue: versionId);
            }

            foreach (var (doctorId, serviceId) in new[]
            {
                (DoctorKovalev, ServiceDiagnostics),
                (DoctorKovalev, ServiceVeneers),
                (DoctorMorozov, ServiceDiagnostics),
                (DoctorMorozov, ServiceImplants),
                (DoctorSokolova, ServiceDiagnostics),
                (DoctorSokolova, ServiceMicroscope),
                (DoctorVolkova, ServiceDiagnostics),
                (DoctorVolkova, ServiceAligners),
                (DoctorLebedeva, ServiceHygiene)
            })
            {
                migrationBuilder.DeleteData(
                    table: "DoctorServices",
                    keyColumns: new[] { "DoctorId", "ServiceId" },
                    keyValues: new object[] { doctorId, serviceId });
            }

            foreach (var doctorId in new[] { DoctorKovalev, DoctorMorozov, DoctorSokolova, DoctorVolkova, DoctorLebedeva })
            {
                migrationBuilder.DeleteData(table: "Doctors", keyColumn: "Id", keyValue: doctorId);
            }

            foreach (var roomId in new[] { Room1, Room2, Room3, Room4 })
            {
                migrationBuilder.DeleteData(table: "Rooms", keyColumn: "Id", keyValue: roomId);
            }
        }
    }
}
