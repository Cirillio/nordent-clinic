using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nordent.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CreateBookingIdempotencies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BookingIdempotencies",
                columns: table => new
                {
                    Key = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestDigest = table.Column<byte[]>(type: "binary(32)", nullable: false),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    OriginalStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingIdempotencies", x => x.Key);
                    table.ForeignKey(
                        name: "FK_BookingIdempotencies_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "Bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BookingIdempotencies_BookingId",
                table: "BookingIdempotencies",
                column: "BookingId");

            // Исходный ответ является неизменяемым, в том числе при отмене записи.
            migrationBuilder.Sql("""
                CREATE TRIGGER [dbo].[TR_BookingIdempotencies_Immutable]
                ON [dbo].[BookingIdempotencies]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM deleted)
                        THROW 50004, 'Idempotency snapshot is immutable.', 1;
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [dbo].[TR_BookingIdempotencies_Immutable];");
            migrationBuilder.DropTable(
                name: "BookingIdempotencies");
        }
    }
}
