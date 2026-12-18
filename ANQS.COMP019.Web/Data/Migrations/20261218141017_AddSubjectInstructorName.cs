using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ANQS.COMP019.Web.Data.Migrations;

/// <inheritdoc />
public partial class _20261218141017_AddSubjectInstructorName : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "InstructorName",
            table: "Subjects",
            type: "nvarchar(120)",
            maxLength: 120,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "InstructorName",
            table: "Subjects");
    }
}
