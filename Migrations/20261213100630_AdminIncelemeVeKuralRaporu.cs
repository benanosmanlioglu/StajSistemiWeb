using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajSistemiWeb.Migrations
{
    /// <inheritdoc />
    public partial class AdminIncelemeVeKuralRaporu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AdminNotu",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OkumaKaynagi",
                table: "Ek16Belgeleri",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "DogrulamaKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BelgeId = table.Column<int>(type: "INTEGER", nullable: false),
                    OgrenciNo = table.Column<string>(type: "TEXT", nullable: false),
                    KuralAdi = table.Column<string>(type: "TEXT", nullable: false),
                    Basarili = table.Column<bool>(type: "INTEGER", nullable: false),
                    HataMesaji = table.Column<string>(type: "TEXT", nullable: true),
                    UyariMesaji = table.Column<string>(type: "TEXT", nullable: true),
                    ElleKontrolGerekli = table.Column<bool>(type: "INTEGER", nullable: false),
                    DenetimZamani = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DogrulamaKayitlari", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DogrulamaKayitlari_BelgeId",
                table: "DogrulamaKayitlari",
                column: "BelgeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DogrulamaKayitlari");

            migrationBuilder.DropColumn(
                name: "AdminNotu",
                table: "Ek16Belgeleri");

            migrationBuilder.DropColumn(
                name: "OkumaKaynagi",
                table: "Ek16Belgeleri");
        }
    }
}
