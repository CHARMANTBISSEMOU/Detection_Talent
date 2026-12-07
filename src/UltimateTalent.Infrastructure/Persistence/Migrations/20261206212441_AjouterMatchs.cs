using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UltimateTalent.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjouterMatchs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Equipes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClubId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nom = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Equipes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Equipes_ClubProfiles_ClubId",
                        column: x => x.ClubId,
                        principalTable: "ClubProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Matchs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EquipeDomicileId = table.Column<Guid>(type: "uuid", nullable: false),
                    EquipeExterieureId = table.Column<Guid>(type: "uuid", nullable: false),
                    DateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Saison = table.Column<string>(type: "text", nullable: false),
                    Competition = table.Column<string>(type: "text", nullable: false),
                    ButsDomicile = table.Column<int>(type: "integer", nullable: true),
                    ButsExterieur = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Matchs", x => x.Id);
                    table.CheckConstraint("CK_Matchs_EquipesDistinctes", "\"EquipeDomicileId\" <> \"EquipeExterieureId\"");
                    table.ForeignKey(
                        name: "FK_Matchs_Equipes_EquipeDomicileId",
                        column: x => x.EquipeDomicileId,
                        principalTable: "Equipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Matchs_Equipes_EquipeExterieureId",
                        column: x => x.EquipeExterieureId,
                        principalTable: "Equipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Participations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    JoueurId = table.Column<Guid>(type: "uuid", nullable: false),
                    EquipeId = table.Column<Guid>(type: "uuid", nullable: false),
                    PosteJoue = table.Column<string>(type: "text", nullable: false),
                    MinutesJouees = table.Column<int>(type: "integer", nullable: false),
                    Buts = table.Column<int>(type: "integer", nullable: true),
                    PassesDecisives = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Participations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Participations_Equipes_EquipeId",
                        column: x => x.EquipeId,
                        principalTable: "Equipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Participations_Matchs_MatchId",
                        column: x => x.MatchId,
                        principalTable: "Matchs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Participations_PlayerProfiles_JoueurId",
                        column: x => x.JoueurId,
                        principalTable: "PlayerProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Equipes_ClubId",
                table: "Equipes",
                column: "ClubId");

            migrationBuilder.CreateIndex(
                name: "IX_Matchs_EquipeDomicileId",
                table: "Matchs",
                column: "EquipeDomicileId");

            migrationBuilder.CreateIndex(
                name: "IX_Matchs_EquipeExterieureId",
                table: "Matchs",
                column: "EquipeExterieureId");

            migrationBuilder.CreateIndex(
                name: "IX_Participations_EquipeId",
                table: "Participations",
                column: "EquipeId");

            migrationBuilder.CreateIndex(
                name: "IX_Participations_JoueurId",
                table: "Participations",
                column: "JoueurId");

            migrationBuilder.CreateIndex(
                name: "IX_Participations_MatchId_JoueurId",
                table: "Participations",
                columns: new[] { "MatchId", "JoueurId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Participations");

            migrationBuilder.DropTable(
                name: "Matchs");

            migrationBuilder.DropTable(
                name: "Equipes");
        }
    }
}
