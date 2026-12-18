using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ANQS.COMP019.Web.Data.Migrations;

/// <inheritdoc />
public partial class _20261218125715_AddPendingStudentNumber : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "PendingStudentNumber",
            table: "AspNetUsers",
            type: "nvarchar(32)",
            maxLength: 32,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "PendingStudentNumberRequestedAt",
            table: "AspNetUsers",
            type: "datetimeoffset",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "PendingStudentNumber",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "PendingStudentNumberRequestedAt",
            table: "AspNetUsers");
    }
}
