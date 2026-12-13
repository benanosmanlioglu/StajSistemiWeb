using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajSistemiWeb.Migrations
{
    /// <inheritdoc />
    public partial class SaglikYardimStatusu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "SaglikSigortasiVarMi",
                table: "Kullanicilar",
                newName: "SaglikYardimStatusu");

            // Eski bool sütunu 1 (true) / 0 (false) tutuyordu. Sigortası olan (true) → 1 "Genel sağlık
            // sigortası", olmayan (false) → 6 "Herhangi bir sosyal güvencem yok" olarak çevrilir.
            migrationBuilder.Sql(
                "UPDATE Kullanicilar SET SaglikYardimStatusu = 6 WHERE Rol = 'Ogrenci' AND SaglikYardimStatusu = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // 1 → true, diğer statüler → false
            migrationBuilder.Sql(
                "UPDATE Kullanicilar SET SaglikYardimStatusu = CASE WHEN SaglikYardimStatusu = 1 THEN 1 ELSE 0 END WHERE Rol = 'Ogrenci';");

            migrationBuilder.RenameColumn(
                name: "SaglikYardimStatusu",
                table: "Kullanicilar",
                newName: "SaglikSigortasiVarMi");
        }
    }
}
