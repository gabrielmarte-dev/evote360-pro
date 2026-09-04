using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddElectionParticipantTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ElectionCandidateParticipations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ElectionId = table.Column<int>(type: "int", nullable: false),
                    CandidateId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ElectionCandidateParticipations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ElectionCandidateParticipations_Candidates_CandidateId",
                        column: x => x.CandidateId,
                        principalTable: "Candidates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ElectionCandidateParticipations_Elections_ElectionId",
                        column: x => x.ElectionId,
                        principalTable: "Elections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ElectionOfficeParticipations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ElectionId = table.Column<int>(type: "int", nullable: false),
                    ElectiveOfficeId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ElectionOfficeParticipations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ElectionOfficeParticipations_Elections_ElectionId",
                        column: x => x.ElectionId,
                        principalTable: "Elections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ElectionOfficeParticipations_ElectiveOffices_ElectiveOfficeId",
                        column: x => x.ElectiveOfficeId,
                        principalTable: "ElectiveOffices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ElectionPartyParticipations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ElectionId = table.Column<int>(type: "int", nullable: false),
                    PoliticalPartyId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ElectionPartyParticipations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ElectionPartyParticipations_Elections_ElectionId",
                        column: x => x.ElectionId,
                        principalTable: "Elections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ElectionPartyParticipations_PoliticalParties_PoliticalPartyId",
                        column: x => x.PoliticalPartyId,
                        principalTable: "PoliticalParties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ElectionCandidateParticipations_CandidateId",
                table: "ElectionCandidateParticipations",
                column: "CandidateId");

            migrationBuilder.CreateIndex(
                name: "IX_ElectionCandidateParticipations_ElectionId_CandidateId",
                table: "ElectionCandidateParticipations",
                columns: new[] { "ElectionId", "CandidateId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ElectionOfficeParticipations_ElectionId_ElectiveOfficeId",
                table: "ElectionOfficeParticipations",
                columns: new[] { "ElectionId", "ElectiveOfficeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ElectionOfficeParticipations_ElectiveOfficeId",
                table: "ElectionOfficeParticipations",
                column: "ElectiveOfficeId");

            migrationBuilder.CreateIndex(
                name: "IX_ElectionPartyParticipations_ElectionId_PoliticalPartyId",
                table: "ElectionPartyParticipations",
                columns: new[] { "ElectionId", "PoliticalPartyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ElectionPartyParticipations_PoliticalPartyId",
                table: "ElectionPartyParticipations",
                column: "PoliticalPartyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ElectionCandidateParticipations");

            migrationBuilder.DropTable(
                name: "ElectionOfficeParticipations");

            migrationBuilder.DropTable(
                name: "ElectionPartyParticipations");
        }
    }
}
