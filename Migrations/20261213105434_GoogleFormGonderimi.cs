using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajSistemiWeb.Migrations
{
    /// <inheritdoc />
    public partial class GoogleFormGonderimi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GoogleFormDurumu",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "Gonderilmedi");

            migrationBuilder.AddColumn<string>(
                name: "GoogleFormEslesmeyenSorular",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "GoogleFormGonderilenler",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<DateTime>(
                name: "GoogleFormGonderimZamani",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GoogleFormSonucMesaji",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GoogleFormDurumu",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "GoogleFormEslesmeyenSorular",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "GoogleFormGonderilenler",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "GoogleFormGonderimZamani",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "GoogleFormSonucMesaji",
                table: "Ek16Belgeleri");
        }
    }
}
