using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajSistemiWeb.Migrations
{
    /// <inheritdoc />
    public partial class IlkKurulum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GirisLoglari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KullaniciId = table.Column<int>(type: "INTEGER", nullable: true),
                    GirilenKimlik = table.Column<string>(type: "TEXT", nullable: false),
                    Basarili = table.Column<bool>(type: "INTEGER", nullable: false),
                    IpAdresi = table.Column<string>(type: "TEXT", nullable: true),
                    Aciklama = table.Column<string>(type: "TEXT", nullable: true),
                    Zaman = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GirisLoglari", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kullanicilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Eposta = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: false),
                    Rol = table.Column<string>(type: "TEXT", maxLength: 13, nullable: false),
                    HataliGirisSayisi = table.Column<int>(type: "INTEGER", nullable: false),
                    KilitliMi = table.Column<bool>(type: "INTEGER", nullable: false),
                    OlusturulmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TcKimlikNo = table.Column<string>(type: "TEXT", nullable: true),
                    OgrenciNo = table.Column<string>(type: "TEXT", nullable: true),
                    Ad = table.Column<string>(type: "TEXT", nullable: true),
                    Soyad = table.Column<string>(type: "TEXT", nullable: true),
                    Uyruk = table.Column<string>(type: "TEXT", nullable: true),
                    Bolum = table.Column<string>(type: "TEXT", nullable: true),
                    DogumTarihi = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Adres = table.Column<string>(type: "TEXT", nullable: true),
                    Telefon = table.Column<string>(type: "TEXT", nullable: true),
                    TamamlananStajGunu = table.Column<int>(type: "INTEGER", nullable: true),
                    SaglikSigortasiVarMi = table.Column<bool>(type: "INTEGER", nullable: true),
                    Ek16TeslimYili = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanicilar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ek16Belgeleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OgrenciId = table.Column<int>(type: "INTEGER", nullable: false),
                    TcKimlikNo = table.Column<string>(type: "TEXT", nullable: false),
                    DosyaAdi = table.Column<string>(type: "TEXT", nullable: false),
                    DosyaYolu = table.Column<string>(type: "TEXT", nullable: false),
                    DosyaFormati = table.Column<string>(type: "TEXT", nullable: false),
                    GoogleFormUrl = table.Column<string>(type: "TEXT", nullable: false),
                    BaslangicTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    BitisTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ToplamIsGunu = table.Column<int>(type: "INTEGER", nullable: false),
                    YuklemeTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SecilenHaftalikGunler = table.Column<string>(type: "TEXT", nullable: false),
                    FirmaAdi = table.Column<string>(type: "TEXT", nullable: false),
                    MuhendisAdi = table.Column<string>(type: "TEXT", nullable: false),
                    MuhendisUnvani = table.Column<string>(type: "TEXT", nullable: false),
                    MuhendisOdaSicilNo = table.Column<string>(type: "TEXT", nullable: false),
                    IsyerindekiMuhendisSayisi = table.Column<int>(type: "INTEGER", nullable: false),
                    MuhendisBolumu = table.Column<string>(type: "TEXT", nullable: false),
                    KaseVeImzaVarMi = table.Column<bool>(type: "INTEGER", nullable: false),
                    OgrenciOnayVarMi = table.Column<bool>(type: "INTEGER", nullable: false),
                    DanismanOnayVarMi = table.Column<bool>(type: "INTEGER", nullable: false),
                    Durum = table.Column<string>(type: "TEXT", nullable: false),
                    KilitliMi = table.Column<bool>(type: "INTEGER", nullable: false),
                    HataKayitlari = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ek16Belgeleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ek16Belgeleri_Kullanicilar_OgrenciId",
                        column: x => x.OgrenciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ek16Belgeleri_OgrenciId",
                table: "Ek16Belgeleri",
                column: "OgrenciId");

            migrationBuilder.CreateIndex(
                name: "IX_GirisLoglari_Zaman",
                table: "GirisLoglari",
                column: "Zaman");

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_Eposta",
                table: "Kullanicilar",
                column: "Eposta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_OgrenciNo",
                table: "Kullanicilar",
                column: "OgrenciNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_TcKimlikNo",
                table: "Kullanicilar",
                column: "TcKimlikNo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Ek16Belgeleri");

            migrationBuilder.DropTable(
                name: "GirisLoglari");

            migrationBuilder.DropTable(
                name: "Kullanicilar");
        }
    }
}
