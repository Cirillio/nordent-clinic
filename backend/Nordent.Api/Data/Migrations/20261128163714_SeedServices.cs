using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nordent.Api.Data.Migrations
{
    // Создаёт исходный каталог клиники как отдельный шаг истории миграций.
    public partial class SeedServices : Migration
    {
        // Заполняет пустой каталог шестью услугами из бизнес-концепции.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Services",
                columns: new[] { "Id", "Name", "Price", "IsStartingPrice", "DurationMinutes", "IsActive" },
                values: new object[,]
                {
                    { new Guid("11111111-1111-1111-1111-111111111101"), "Первичная 3D-диагностика и план лечения", 2500.00m, false, 60, true },
                    { new Guid("11111111-1111-1111-1111-111111111102"), "Виниры и эстетика", 45000.00m, true, 90, true },
                    { new Guid("11111111-1111-1111-1111-111111111103"), "Имплантация и хирургия", 52000.00m, true, 90, true },
                    { new Guid("11111111-1111-1111-1111-111111111104"), "Элайнеры (ортодонтия)", 180000.00m, true, 45, true },
                    { new Guid("11111111-1111-1111-1111-111111111105"), "Лечение под микроскопом", 14500.00m, true, 60, true },
                    { new Guid("11111111-1111-1111-1111-111111111106"), "Бережная гигиена (GBT-протокол)", 7900.00m, false, 45, true }
                });
        }

        // При откате удаляет только строки, внесённые этой миграцией.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var id in new[]
            {
                new Guid("11111111-1111-1111-1111-111111111101"),
                new Guid("11111111-1111-1111-1111-111111111102"),
                new Guid("11111111-1111-1111-1111-111111111103"),
                new Guid("11111111-1111-1111-1111-111111111104"),
                new Guid("11111111-1111-1111-1111-111111111105"),
                new Guid("11111111-1111-1111-1111-111111111106")
            })
            {
                migrationBuilder.DeleteData(table: "Services", keyColumn: "Id", keyValue: id);
            }
        }
    }
}
