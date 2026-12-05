using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ANQS.COMP019.Web.Data.Migrations;

/// <inheritdoc />
public partial class _20261205202418_AddEnrollmentAndOfficerFields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "EnrollmentStatus",
            table: "AspNetUsers",
            type: "nvarchar(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Regular");

        migrationBuilder.AddColumn<string>(
            name: "OfficerPosition",
            table: "AspNetUsers",
            type: "nvarchar(50)",
            maxLength: 50,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "EnrollmentStatus",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "OfficerPosition",
            table: "AspNetUsers");
    }
}
