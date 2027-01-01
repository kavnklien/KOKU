using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ANQS.COMP019.Web.Data.Migrations;

/// <inheritdoc />
public partial class _20270101180000_AddUserLoginTracking : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "LastLoginAt",
            table: "AspNetUsers",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "LoginCount",
            table: "AspNetUsers",
            type: "int",
            nullable: false,
            defaultValue: 0);

        // Backward-compatibility backfill: existing approved ACTIVE accounts are treated as returning users
        // ("Welcome back, {FirstName}!") on current and future sessions without manual SQL edits,
        // while pending and newly registered users start at LoginCount = 0 and receive "Welcome, {FirstName}!"
        // on their first sign-in.
        migrationBuilder.Sql(
            "UPDATE [AspNetUsers] SET [LoginCount] = 1 WHERE [IsApproved] = 1 AND [AccountStatus] = N'ACTIVE' AND [LoginCount] = 0;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "LastLoginAt",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "LoginCount",
            table: "AspNetUsers");
    }
}
