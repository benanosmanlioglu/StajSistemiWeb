using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajSistemiWeb.Migrations
{
    /// <inheritdoc />
    public partial class HesapVeVeriSetiAyrimi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VeriSetiKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OgrenciNo = table.Column<string>(type: "TEXT", nullable: false),
                    TcKimlikNo = table.Column<string>(type: "TEXT", nullable: false),
                    Uyruk = table.Column<string>(type: "TEXT", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", nullable: false),
                    Soyad = table.Column<string>(type: "TEXT", nullable: false),
                    Bolum = table.Column<string>(type: "TEXT", nullable: false),
                    DogumTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Eposta = table.Column<string>(type: "TEXT", nullable: false),
                    Telefon = table.Column<string>(type: "TEXT", nullable: false),
                    Adres = table.Column<string>(type: "TEXT", nullable: false),
                    Ek16TeslimYili = table.Column<string>(type: "TEXT", nullable: false),
                    TamamlananStajGunu = table.Column<int>(type: "INTEGER", nullable: false),
                    SaglikYardimStatusu = table.Column<int>(type: "INTEGER", nullable: false),
                    YuklenmeZamani = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeriSetiKayitlari", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VeriSetiKayitlari_OgrenciNo",
                table: "VeriSetiKayitlari",
                column: "OgrenciNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VeriSetiKayitlari_TcKimlikNo",
                table: "VeriSetiKayitlari",
                column: "TcKimlikNo");
            // Hesaplar ve veri seti ayrıldı. Şimdiye kadar veri setinden (CSV) oluşturulan öğrenci satırları veri seti
            // tablosuna da kopyalanır: admin karşılaştırması hemen çalışır, mevcut hesaplar silinmez.
            // Ek16TeslimYili hesaplardan kaldırılmadan önce kopyalanır.
            migrationBuilder.Sql(@"
INSERT INTO VeriSetiKayitlari (OgrenciNo, TcKimlikNo, Uyruk, Ad, Soyad, Bolum, DogumTarihi, Eposta, Telefon, Adres,
                               Ek16TeslimYili, TamamlananStajGunu, SaglikYardimStatusu, YuklenmeZamani)
SELECT OgrenciNo, TcKimlikNo, COALESCE(Uyruk, ''), Ad, Soyad, COALESCE(Bolum, ''), DogumTarihi, Eposta,
       COALESCE(Telefon, ''), COALESCE(Adres, ''), COALESCE(Ek16TeslimYili, ''), COALESCE(TamamlananStajGunu, 0),
       COALESCE(SaglikYardimStatusu, 0), OlusturulmaTarihi
FROM Kullanicilar
WHERE Rol = 'Ogrenci' AND OgrenciNo IS NOT NULL;");

            migrationBuilder.DropIndex(
                name: "IX_Kullanicilar_TcKimlikNo",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "Ek16TeslimYili",
                table: "Kullanicilar");

            migrationBuilder.AddColumn<string>(
                name: "AdminDuzeltmeleri",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "BeyanFirmaAdi",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "BeyanMuhendisSayisi",
                table: "Ek16Belgeleri",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BeyanOgretimYili",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "BeyanUcretAliyorMu",
                table: "Ek16Belgeleri",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "BeyanYurtdisiStajiMi",
                table: "Ek16Belgeleri",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_TcKimlikNo",
                table: "Kullanicilar",
                column: "TcKimlikNo",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Kullanicilar_TcKimlikNo",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "AdminDuzeltmeleri",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "BeyanFirmaAdi",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "BeyanMuhendisSayisi",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "BeyanOgretimYili",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "BeyanUcretAliyorMu",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "BeyanYurtdisiStajiMi",
                table: "Ek16Belgeleri");

            migrationBuilder.AddColumn<string>(
                name: "Ek16TeslimYili",
                table: "Kullanicilar",
                type: "TEXT",
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE Kullanicilar SET Ek16TeslimYili =
    (SELECT v.Ek16TeslimYili FROM VeriSetiKayitlari v WHERE v.OgrenciNo = Kullanicilar.OgrenciNo)
WHERE Rol = 'Ogrenci';");

            migrationBuilder.DropTable(
                name: "VeriSetiKayitlari");

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_TcKimlikNo",
                table: "Kullanicilar",
                column: "TcKimlikNo");
        }
    }
}
