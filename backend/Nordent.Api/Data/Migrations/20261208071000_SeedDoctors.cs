using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Nordent.Api.Data;

#nullable disable

namespace Nordent.Api.Data.Migrations;

// Учебные данные: имена вымышлены и предназначены для разработки.
[DbContext(typeof(AppDbContext))]
[Migration("20261208071000_SeedDoctors")]
public partial class SeedDoctors : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "Doctors",
            columns: new[] { "Id", "Name", "IsActive" },
            columnTypes: new[] { "uniqueidentifier", "nvarchar(200)", "bit" },
            values: new object[,]
            {
                { new Guid("22222222-2222-2222-2222-222222222101"), "Анна Иванова", true },
                { new Guid("22222222-2222-2222-2222-222222222102"), "Мария Петрова", true },
                { new Guid("22222222-2222-2222-2222-222222222103"), "Дмитрий Соколов", true },
                { new Guid("22222222-2222-2222-2222-222222222104"), "Елена Кузнецова", true }
            });

        migrationBuilder.InsertData(
            table: "DoctorServices",
            columns: new[] { "DoctorId", "ServiceId" },
            columnTypes: new[] { "uniqueidentifier", "uniqueidentifier" },
            values: new object[,]
            {
                { new Guid("22222222-2222-2222-2222-222222222101"), new Guid("11111111-1111-1111-1111-111111111101") },
                { new Guid("22222222-2222-2222-2222-222222222101"), new Guid("11111111-1111-1111-1111-111111111106") },
                { new Guid("22222222-2222-2222-2222-222222222102"), new Guid("11111111-1111-1111-1111-111111111101") },
                { new Guid("22222222-2222-2222-2222-222222222102"), new Guid("11111111-1111-1111-1111-111111111102") },
                { new Guid("22222222-2222-2222-2222-222222222103"), new Guid("11111111-1111-1111-1111-111111111103") },
                { new Guid("22222222-2222-2222-2222-222222222103"), new Guid("11111111-1111-1111-1111-111111111105") },
                { new Guid("22222222-2222-2222-2222-222222222104"), new Guid("11111111-1111-1111-1111-111111111104") }
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Remove only the links introduced by this migration.
        foreach (var (doctor, service) in new[]
        {
            ("101", "101"), ("101", "106"), ("102", "101"), ("102", "102"),
            ("103", "103"), ("103", "105"), ("104", "104")
        })
        {
            migrationBuilder.DeleteData("DoctorServices", new[] { "DoctorId", "ServiceId" },
                new[] { "uniqueidentifier", "uniqueidentifier" }, new object[] { new Guid($"22222222-2222-2222-2222-222222222{doctor}"), new Guid($"11111111-1111-1111-1111-111111111{service}") });
        }

        foreach (var suffix in new[] { "101", "102", "103", "104" })
        {
            migrationBuilder.DeleteData("Doctors", "Id", "uniqueidentifier", new Guid($"22222222-2222-2222-2222-222222222{suffix}"));
        }
    }
}
