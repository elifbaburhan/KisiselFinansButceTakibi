using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KisiselFinansApp.Data.Migrations
{
    /// <inheritdoc />
    public partial class KartVeGirisSifresi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Banka",
                table: "Hesaplar",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "KartLimiti",
                table: "Hesaplar",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Tip",
                table: "Hesaplar",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "BankaKarti");

            migrationBuilder.CreateTable(
                name: "Kullanicilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    SifreOzeti = table.Column<byte[]>(type: "BLOB", nullable: false),
                    SifreTuzu = table.Column<byte[]>(type: "BLOB", nullable: false),
                    TekrarSayisi = table.Column<int>(type: "INTEGER", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanicilar", x => x.Id);
                });

            migrationBuilder.UpdateData(
                table: "Hesaplar",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Banka", "KartLimiti", "Tip" },
                values: new object[] { "", 0m, "Nakit" });

            migrationBuilder.UpdateData(
                table: "Hesaplar",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Banka", "KartLimiti", "Tip" },
                values: new object[] { "", 0m, "BankaKarti" });

            migrationBuilder.UpdateData(
                table: "Hesaplar",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Banka", "KartLimiti", "Tip" },
                values: new object[] { "", 0m, "KrediKarti" });

            migrationBuilder.UpdateData(
                table: "Hesaplar",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Banka", "KartLimiti", "Tip" },
                values: new object[] { "", 0m, "Birikim" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "Banka",
                table: "Hesaplar");

            migrationBuilder.DropColumn(
                name: "KartLimiti",
                table: "Hesaplar");

            migrationBuilder.DropColumn(
                name: "Tip",
                table: "Hesaplar");
        }
    }
}
