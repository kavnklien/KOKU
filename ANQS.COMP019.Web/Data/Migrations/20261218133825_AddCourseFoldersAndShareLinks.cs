using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ANQS.COMP019.Web.Data.Migrations;

/// <inheritdoc />
public partial class _20261218133825_AddCourseFoldersAndShareLinks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ArchivedAt",
            table: "Subjects",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "CourseFolderId",
            table: "Subjects",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsArchived",
            table: "Subjects",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "CourseFolders",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                SectionName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                AcademicYear = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Semester = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                ShareToken = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                IsShareLinkEnabled = table.Column<bool>(type: "bit", nullable: false),
                IsArchived = table.Column<bool>(type: "bit", nullable: false),
                ArchivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CourseFolders", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Subjects_CourseFolderId_CourseCode",
            table: "Subjects",
            columns: new[] { "CourseFolderId", "CourseCode" },
            unique: true,
            filter: "[CourseFolderId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_CourseFolders_SectionName_AcademicYear_Semester",
            table: "CourseFolders",
            columns: new[] { "SectionName", "AcademicYear", "Semester" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CourseFolders_ShareToken",
            table: "CourseFolders",
            column: "ShareToken",
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Subjects_CourseFolders_CourseFolderId",
            table: "Subjects",
            column: "CourseFolderId",
            principalTable: "CourseFolders",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Subjects_CourseFolders_CourseFolderId",
            table: "Subjects");

        migrationBuilder.DropTable(
            name: "CourseFolders");

        migrationBuilder.DropIndex(
            name: "IX_Subjects_CourseFolderId_CourseCode",
            table: "Subjects");

        migrationBuilder.DropColumn(
            name: "ArchivedAt",
            table: "Subjects");

        migrationBuilder.DropColumn(
            name: "CourseFolderId",
            table: "Subjects");

        migrationBuilder.DropColumn(
            name: "IsArchived",
            table: "Subjects");
    }
}
