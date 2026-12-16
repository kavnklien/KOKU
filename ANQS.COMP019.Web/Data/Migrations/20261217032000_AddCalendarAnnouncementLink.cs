using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ANQS.COMP019.Web.Data.Migrations;

/// <inheritdoc />
public partial class _20261217032000_AddCalendarAnnouncementLink : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "AnnouncementID",
            table: "Calendars",
            type: "int",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Calendars_AnnouncementID",
            table: "Calendars",
            column: "AnnouncementID",
            unique: true,
            filter: "[AnnouncementID] IS NOT NULL");

        migrationBuilder.AddForeignKey(
            name: "FK_Calendars_Announcements_AnnouncementID",
            table: "Calendars",
            column: "AnnouncementID",
            principalTable: "Announcements",
            principalColumn: "AnnouncementID");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Calendars_Announcements_AnnouncementID",
            table: "Calendars");

        migrationBuilder.DropIndex(
            name: "IX_Calendars_AnnouncementID",
            table: "Calendars");

        migrationBuilder.DropColumn(
            name: "AnnouncementID",
            table: "Calendars");
    }
}
