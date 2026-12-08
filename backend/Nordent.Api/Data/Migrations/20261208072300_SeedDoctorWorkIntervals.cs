using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Nordent.Api.Data;

#nullable disable

namespace Nordent.Api.Data.Migrations;

// Фиксированные демонстрационные интервалы не являются реальным расписанием клиники.
[DbContext(typeof(AppDbContext))]
[Migration("20261208072300_SeedDoctorWorkIntervals")]
public partial class SeedDoctorWorkIntervals : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "DoctorWorkIntervals",
            columns: new[] { "Id", "DoctorId", "Date", "StartTime", "EndTime" },
            columnTypes: new[] { "uniqueidentifier", "uniqueidentifier", "date", "time", "time" },
            values: new object[,]
            {
                { new Guid("33333333-3333-3333-3333-333333333101"), new Guid("22222222-2222-2222-2222-222222222101"), new DateOnly(2030, 1, 15), new TimeOnly(9, 0), new TimeOnly(13, 0) },
                { new Guid("33333333-3333-3333-3333-333333333102"), new Guid("22222222-2222-2222-2222-222222222102"), new DateOnly(2030, 1, 15), new TimeOnly(10, 0), new TimeOnly(14, 0) },
                { new Guid("33333333-3333-3333-3333-333333333103"), new Guid("22222222-2222-2222-2222-222222222103"), new DateOnly(2030, 1, 15), new TimeOnly(9, 0), new TimeOnly(13, 0) },
                { new Guid("33333333-3333-3333-3333-333333333104"), new Guid("22222222-2222-2222-2222-222222222104"), new DateOnly(2030, 1, 15), new TimeOnly(10, 0), new TimeOnly(14, 0) }
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var suffix in new[] { "101", "102", "103", "104" })
            migrationBuilder.DeleteData("DoctorWorkIntervals", "Id", "uniqueidentifier", new Guid($"33333333-3333-3333-3333-333333333{suffix}"));
    }
}
