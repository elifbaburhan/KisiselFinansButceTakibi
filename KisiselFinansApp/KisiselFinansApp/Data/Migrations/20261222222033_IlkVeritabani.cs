using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace KisiselFinansApp.Data.Migrations
{
    /// <inheritdoc />
    public partial class IlkVeritabani : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Hesaplar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    AcilisBakiyesi = table.Column<decimal>(type: "TEXT", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hesaplar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kategoriler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Tur = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    VarsayilanMi = table.Column<bool>(type: "INTEGER", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kategoriler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kumbaralar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    MevcutTutar = table.Column<decimal>(type: "TEXT", nullable: false),
                    HedefTutar = table.Column<decimal>(type: "TEXT", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kumbaralar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ButceHedefleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KategoriId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ay = table.Column<int>(type: "INTEGER", nullable: false),
                    Yil = table.Column<int>(type: "INTEGER", nullable: false),
                    AylikLimit = table.Column<decimal>(type: "TEXT", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ButceHedefleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ButceHedefleri_Kategoriler_KategoriId",
                        column: x => x.KategoriId,
                        principalTable: "Kategoriler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TekrarlayanIslemler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Baslik = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    Tur = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    KategoriId = table.Column<int>(type: "INTEGER", nullable: false),
                    HesapId = table.Column<int>(type: "INTEGER", nullable: false),
                    OdemeYontemi = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Tutar = table.Column<decimal>(type: "TEXT", nullable: false),
                    AyinGunu = table.Column<int>(type: "INTEGER", nullable: false),
                    AktifMi = table.Column<bool>(type: "INTEGER", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TekrarlayanIslemler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TekrarlayanIslemler_Hesaplar_HesapId",
                        column: x => x.HesapId,
                        principalTable: "Hesaplar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TekrarlayanIslemler_Kategoriler_KategoriId",
                        column: x => x.KategoriId,
                        principalTable: "Kategoriler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Islemler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    HesapId = table.Column<int>(type: "INTEGER", nullable: false),
                    KategoriId = table.Column<int>(type: "INTEGER", nullable: false),
                    TekrarlayanIslemId = table.Column<int>(type: "INTEGER", nullable: true),
                    Tur = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    Tutar = table.Column<decimal>(type: "TEXT", nullable: false),
                    Tarih = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                    OdemeYontemi = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    TaksitSayisi = table.Column<int>(type: "INTEGER", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Islemler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Islemler_Hesaplar_HesapId",
                        column: x => x.HesapId,
                        principalTable: "Hesaplar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Islemler_Kategoriler_KategoriId",
                        column: x => x.KategoriId,
                        principalTable: "Kategoriler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Islemler_TekrarlayanIslemler_TekrarlayanIslemId",
                        column: x => x.TekrarlayanIslemId,
                        principalTable: "TekrarlayanIslemler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "Hesaplar",
                columns: new[] { "Id", "AcilisBakiyesi", "Ad", "OlusturmaTarihi" },
                values: new object[,]
                {
                    { 1, 2500m, "Nakit", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 2, 18500m, "Vadesiz Hesap", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 3, 0m, "Kredi Kartı", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 4, 35000m, "Birikim Hesabı", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) }
                });

            migrationBuilder.InsertData(
                table: "Kategoriler",
                columns: new[] { "Id", "Ad", "OlusturmaTarihi", "Tur", "VarsayilanMi" },
                values: new object[,]
                {
                    { 1, "Kira / Faturalar", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Gider", true },
                    { 2, "Market / Gıda", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Gider", true },
                    { 3, "Ulaşım", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Gider", true },
                    { 4, "Eğitim / Kitap", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Gider", true },
                    { 5, "Sosyal / Kafe", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Gider", true },
                    { 6, "Sağlık", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Gider", true },
                    { 7, "Maaş", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Gelir", true },
                    { 8, "Ek Gelir", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Gelir", true }
                });

            migrationBuilder.InsertData(
                table: "Kumbaralar",
                columns: new[] { "Id", "Ad", "HedefTutar", "MevcutTutar", "OlusturmaTarihi" },
                values: new object[,]
                {
                    { 1, "Acil Durum Fonu", 50000m, 22000m, new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 2, "Bilgisayar / Ekipman", 40000m, 14500m, new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 3, "Tatil Kumbarası", 20000m, 6000m, new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) }
                });

            migrationBuilder.InsertData(
                table: "ButceHedefleri",
                columns: new[] { "Id", "Ay", "AylikLimit", "KategoriId", "OlusturmaTarihi", "Yil" },
                values: new object[,]
                {
                    { 1, 1, 2500m, 5, new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), 2026 },
                    { 2, 1, 8000m, 2, new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), 2026 },
                    { 3, 1, 3000m, 3, new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), 2026 }
                });

            migrationBuilder.InsertData(
                table: "TekrarlayanIslemler",
                columns: new[] { "Id", "AktifMi", "AyinGunu", "Baslik", "HesapId", "KategoriId", "OdemeYontemi", "OlusturmaTarihi", "Tur", "Tutar" },
                values: new object[,]
                {
                    { 1, true, 15, "Aylık Maaş", 2, 7, "BankaKarti", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Gelir", 45000m },
                    { 2, true, 10, "İnternet & Abonelik", 2, 1, "BankaKarti", new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Gider", 950m }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ButceHedefleri_KategoriId_Yil_Ay",
                table: "ButceHedefleri",
                columns: new[] { "KategoriId", "Yil", "Ay" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Hesaplar_Ad",
                table: "Hesaplar",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Islemler_HesapId",
                table: "Islemler",
                column: "HesapId");

            migrationBuilder.CreateIndex(
                name: "IX_Islemler_KategoriId",
                table: "Islemler",
                column: "KategoriId");

            migrationBuilder.CreateIndex(
                name: "IX_Islemler_Tarih",
                table: "Islemler",
                column: "Tarih");

            migrationBuilder.CreateIndex(
                name: "IX_Islemler_TekrarlayanIslemId",
                table: "Islemler",
                column: "TekrarlayanIslemId");

            migrationBuilder.CreateIndex(
                name: "IX_Kategoriler_Ad_Tur",
                table: "Kategoriler",
                columns: new[] { "Ad", "Tur" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kumbaralar_Ad",
                table: "Kumbaralar",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TekrarlayanIslemler_HesapId",
                table: "TekrarlayanIslemler",
                column: "HesapId");

            migrationBuilder.CreateIndex(
                name: "IX_TekrarlayanIslemler_KategoriId",
                table: "TekrarlayanIslemler",
                column: "KategoriId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ButceHedefleri");

            migrationBuilder.DropTable(
                name: "Islemler");

            migrationBuilder.DropTable(
                name: "Kumbaralar");

            migrationBuilder.DropTable(
                name: "TekrarlayanIslemler");

            migrationBuilder.DropTable(
                name: "Hesaplar");

            migrationBuilder.DropTable(
                name: "Kategoriler");
        }
    }
}
