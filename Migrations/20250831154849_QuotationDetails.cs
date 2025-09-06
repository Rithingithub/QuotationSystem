using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuotationSystem.Migrations
{
    /// <inheritdoc />
    public partial class QuotationDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuotationCoursePrices");

            migrationBuilder.DropTable(
                name: "QuotationCourses");

            migrationBuilder.CreateTable(
                name: "QuotationDetails",
                columns: table => new
                {
                    QuotationDetailId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuotationId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    CourseTypeId = table.Column<int>(type: "int", nullable: false),
                    FullCoursePrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    HalfCoursePrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsCustomPrice = table.Column<bool>(type: "bit", nullable: false),
                    FullCourseStudentCount = table.Column<int>(type: "int", nullable: true),
                    HalfCourseStudentCount = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuotationDetails", x => x.QuotationDetailId);
                    table.ForeignKey(
                        name: "FK_QuotationDetails_CourseTypes_CourseTypeId",
                        column: x => x.CourseTypeId,
                        principalTable: "CourseTypes",
                        principalColumn: "CourseTypeId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QuotationDetails_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QuotationDetails_Quotations_QuotationId",
                        column: x => x.QuotationId,
                        principalTable: "Quotations",
                        principalColumn: "QuotationId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuotationDetails_CourseId",
                table: "QuotationDetails",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_QuotationDetails_CourseTypeId",
                table: "QuotationDetails",
                column: "CourseTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_QuotationDetails_QuotationId",
                table: "QuotationDetails",
                column: "QuotationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuotationDetails");

            migrationBuilder.CreateTable(
                name: "QuotationCourses",
                columns: table => new
                {
                    QuotationCourseId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseOptionId = table.Column<int>(type: "int", nullable: false),
                    QuotationId = table.Column<int>(type: "int", nullable: false),
                    FullCourseStudentCount = table.Column<int>(type: "int", nullable: false),
                    HalfCourseStudentCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuotationCourses", x => x.QuotationCourseId);
                    table.ForeignKey(
                        name: "FK_QuotationCourses_CourseOptions_CourseOptionId",
                        column: x => x.CourseOptionId,
                        principalTable: "CourseOptions",
                        principalColumn: "CourseOptionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuotationCourses_Quotations_QuotationId",
                        column: x => x.QuotationId,
                        principalTable: "Quotations",
                        principalColumn: "QuotationId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuotationCoursePrices",
                columns: table => new
                {
                    QuotationCoursePriceId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuotationCourseId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FullCoursePrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    HalfCoursePrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsCustomPrice = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuotationCoursePrices", x => x.QuotationCoursePriceId);
                    table.ForeignKey(
                        name: "FK_QuotationCoursePrices_QuotationCourses_QuotationCourseId",
                        column: x => x.QuotationCourseId,
                        principalTable: "QuotationCourses",
                        principalColumn: "QuotationCourseId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuotationCoursePrices_QuotationCourseId",
                table: "QuotationCoursePrices",
                column: "QuotationCourseId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuotationCourses_CourseOptionId",
                table: "QuotationCourses",
                column: "CourseOptionId");

            migrationBuilder.CreateIndex(
                name: "IX_QuotationCourses_QuotationId",
                table: "QuotationCourses",
                column: "QuotationId");
        }
    }
}
