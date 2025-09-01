using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace QuotationSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddQuotationStatusTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            //migrationBuilder.DropColumn(
            //    name: "Status",
            //    table: "Quotations");

            //migrationBuilder.AddColumn<int>(
            //    name: "QuotationStatusId",
            //    table: "Quotations",
            //    type: "int",
            //    nullable: false,
            //    defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "QuotationStatuses",
                columns: table => new
                {
                    QuotationStatusId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuotationStatuses", x => x.QuotationStatusId);
                });

            migrationBuilder.InsertData(
                table: "QuotationStatuses",
                columns: new[] { "QuotationStatusId", "Name" },
                values: new object[,]
                {
                    { 1, "Pending" },
                    { 2, "Approved" },
                    { 3, "Declined" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Quotations_QuotationStatusId",
                table: "Quotations",
                column: "QuotationStatusId");

            migrationBuilder.AddForeignKey(
                name: "FK_Quotations_QuotationStatuses_QuotationStatusId",
                table: "Quotations",
                column: "QuotationStatusId",
                principalTable: "QuotationStatuses",
                principalColumn: "QuotationStatusId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Quotations_QuotationStatuses_QuotationStatusId",
                table: "Quotations");

            migrationBuilder.DropTable(
                name: "QuotationStatuses");

            migrationBuilder.DropIndex(
                name: "IX_Quotations_QuotationStatusId",
                table: "Quotations");

            migrationBuilder.DropColumn(
                name: "QuotationStatusId",
                table: "Quotations");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Quotations",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
