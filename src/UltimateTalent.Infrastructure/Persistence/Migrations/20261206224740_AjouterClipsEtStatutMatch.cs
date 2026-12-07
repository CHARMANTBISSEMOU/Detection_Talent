using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UltimateTalent.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjouterClipsEtStatutMatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Statut",
                table: "Matchs",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "ClipsVideo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JoueurId = table.Column<Guid>(type: "uuid", nullable: false),
                    MatchId = table.Column<Guid>(type: "uuid", nullable: true),
                    MediaId = table.Column<Guid>(type: "uuid", nullable: true),
                    Titre = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Origine = table.Column<string>(type: "text", nullable: false),
                    EstSynthetique = table.Column<bool>(type: "boolean", nullable: false),
                    NomFichierAttendu = table.Column<string>(type: "text", nullable: false),
                    CleStockage = table.Column<string>(type: "text", nullable: true),
                    CreeLeUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClipsVideo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClipsVideo_Matchs_MatchId",
                        column: x => x.MatchId,
                        principalTable: "Matchs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ClipsVideo_Media_MediaId",
                        column: x => x.MediaId,
                        principalTable: "Media",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ClipsVideo_PlayerProfiles_JoueurId",
                        column: x => x.JoueurId,
                        principalTable: "PlayerProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AnnotationsVideo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClipId = table.Column<Guid>(type: "uuid", nullable: false),
                    InstantSecondes = table.Column<int>(type: "integer", nullable: false),
                    ActionObservee = table.Column<string>(type: "text", nullable: false),
                    Origine = table.Column<string>(type: "text", nullable: false),
                    StatutValidation = table.Column<string>(type: "text", nullable: false),
                    IdentiteIncertaine = table.Column<bool>(type: "boolean", nullable: false),
                    ModeleIa = table.Column<string>(type: "text", nullable: true),
                    CreeeLeUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnnotationsVideo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AnnotationsVideo_ClipsVideo_ClipId",
                        column: x => x.ClipId,
                        principalTable: "ClipsVideo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnnotationsVideo_ClipId",
                table: "AnnotationsVideo",
                column: "ClipId");

            migrationBuilder.CreateIndex(
                name: "IX_ClipsVideo_JoueurId",
                table: "ClipsVideo",
                column: "JoueurId");

            migrationBuilder.CreateIndex(
                name: "IX_ClipsVideo_MatchId",
                table: "ClipsVideo",
                column: "MatchId");

            migrationBuilder.CreateIndex(
                name: "IX_ClipsVideo_MediaId",
                table: "ClipsVideo",
                column: "MediaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnnotationsVideo");

            migrationBuilder.DropTable(
                name: "ClipsVideo");

            migrationBuilder.DropColumn(
                name: "Statut",
                table: "Matchs");
        }
    }
}
