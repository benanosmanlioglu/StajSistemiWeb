using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajSistemiWeb.Migrations
{
    /// <inheritdoc />
    public partial class Ek16IletisimVeOgretimYili : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OgrenciAdresi",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OgrenciEposta",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OgrenciTelefonu",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OgretimYili",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OgrenciAdresi",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "OgrenciEposta",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "OgrenciTelefonu",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "OgretimYili",
                table: "Ek16Belgeleri");
        }
    }
}
