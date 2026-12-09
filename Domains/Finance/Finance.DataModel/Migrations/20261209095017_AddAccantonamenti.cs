using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.DataModel.Migrations
{
    /// <inheritdoc />
    public partial class AddAccantonamenti : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FondiAccantonamento",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ContoId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SnapshotDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    InitialBalance = table.Column<long>(type: "INTEGER", nullable: false),
                    InitialExpected = table.Column<long>(type: "INTEGER", nullable: false),
                    DayOfMonth = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FondiAccantonamento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FondiAccantonamento_Conti_ContoId",
                        column: x => x.ContoId,
                        principalTable: "Conti",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuoteFondi",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    FondoAccantonamentoId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Amount = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuoteFondi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuoteFondi_FondiAccantonamento_FondoAccantonamentoId",
                        column: x => x.FondoAccantonamentoId,
                        principalTable: "FondiAccantonamento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FondiAccantonamento_ContoId",
                table: "FondiAccantonamento",
                column: "ContoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuoteFondi_FondoAccantonamentoId_ValidFrom",
                table: "QuoteFondi",
                columns: new[] { "FondoAccantonamentoId", "ValidFrom" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuoteFondi");

            migrationBuilder.DropTable(
                name: "FondiAccantonamento");
        }
    }
}
