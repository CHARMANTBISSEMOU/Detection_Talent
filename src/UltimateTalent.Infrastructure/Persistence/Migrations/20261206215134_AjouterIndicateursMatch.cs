using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UltimateTalent.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjouterIndicateursMatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ArretsEffectues",
                table: "Participations",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DuelsGagnes",
                table: "Participations",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DuelsTentes",
                table: "Participations",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PassesReussies",
                table: "Participations",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PassesTentees",
                table: "Participations",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Provenance",
                table: "Participations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Tirs",
                table: "Participations",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TirsCadres",
                table: "Participations",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TirsCadresSubis",
                table: "Participations",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ArretsEffectues",
                table: "Participations");

            migrationBuilder.DropColumn(
                name: "DuelsGagnes",
                table: "Participations");

            migrationBuilder.DropColumn(
                name: "DuelsTentes",
                table: "Participations");

            migrationBuilder.DropColumn(
                name: "PassesReussies",
                table: "Participations");

            migrationBuilder.DropColumn(
                name: "PassesTentees",
                table: "Participations");

            migrationBuilder.DropColumn(
                name: "Provenance",
                table: "Participations");

            migrationBuilder.DropColumn(
                name: "Tirs",
                table: "Participations");

            migrationBuilder.DropColumn(
                name: "TirsCadres",
                table: "Participations");

            migrationBuilder.DropColumn(
                name: "TirsCadresSubis",
                table: "Participations");
        }
    }
}
