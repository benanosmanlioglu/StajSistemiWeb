using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajSistemiWeb.Migrations
{
    /// <inheritdoc />
    public partial class Ek16ResmiFormAlanlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // EF bu üç sütunu yeni sütunlara "yeniden adlandırma" sanıyordu (mühendis unvanı → uyruk,
            // oda sicil no → tarih gibi). Resmi formda olmayan sütunlar silinir, yenileri ayrıca eklenir.
            migrationBuilder.DropColumn(
                name: "MuhendisUnvani",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "MuhendisOdaSicilNo",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "MuhendisAdi",
                table: "Ek16Belgeleri");

            migrationBuilder.AddColumn<string>(
                name: "Uyruk",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "SecilenBaslangicTarihi",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "SecilenBitisTarihi",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AlterColumn<int>(
                name: "IsyerindekiMuhendisSayisi",
                table: "Ek16Belgeleri",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AddColumn<string>(
                name: "AdSoyad",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "BosAlanlar",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<int>(
                name: "CalisanSayisi",
                table: "Ek16Belgeleri",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DogumTarihi",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FirmaAdresi",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FirmaEposta",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FirmaFaksNo",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FirmaHizmetAlani",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FirmaTelefonu",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FirmaWebAdresi",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "HaftaSonuCalisiliyorMu",
                table: "Ek16Belgeleri",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IsverenAdSoyad",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "IsverenEposta",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "IsverenTelefonu",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "IsverenUnvani",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OgrenciNo",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OkunamayanAlanlar",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<int>(
                name: "OncekiStajGunu",
                table: "Ek16Belgeleri",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SaglikYardimStatusu",
                table: "Ek16Belgeleri",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "UcretAliyorMu",
                table: "Ek16Belgeleri",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "YurtdisiStajiMi",
                table: "Ek16Belgeleri",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AdSoyad",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "BosAlanlar",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "CalisanSayisi",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "DogumTarihi",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "FirmaAdresi",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "FirmaEposta",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "FirmaFaksNo",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "FirmaHizmetAlani",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "FirmaTelefonu",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "FirmaWebAdresi",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "HaftaSonuCalisiliyorMu",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "IsverenAdSoyad",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "IsverenEposta",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "IsverenTelefonu",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "IsverenUnvani",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "OgrenciNo",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "OkunamayanAlanlar",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "OncekiStajGunu",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "SaglikYardimStatusu",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "UcretAliyorMu",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "YurtdisiStajiMi",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "Uyruk",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "SecilenBaslangicTarihi",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "SecilenBitisTarihi",
                table: "Ek16Belgeleri");

            migrationBuilder.AddColumn<string>(
                name: "MuhendisUnvani",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MuhendisOdaSicilNo",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MuhendisAdi",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<int>(
                name: "IsyerindekiMuhendisSayisi",
                table: "Ek16Belgeleri",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);
        }
    }
}
