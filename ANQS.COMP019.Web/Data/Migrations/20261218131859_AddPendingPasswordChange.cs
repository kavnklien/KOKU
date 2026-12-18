using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ANQS.COMP019.Web.Data.Migrations;

/// <inheritdoc />
public partial class _20261218131859_AddPendingPasswordChange : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "PendingPasswordHash",
            table: "AspNetUsers",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "PendingPasswordRequestedAt",
            table: "AspNetUsers",
            type: "datetimeoffset",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "PendingPasswordHash",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "PendingPasswordRequestedAt",
            table: "AspNetUsers");
    }
}
