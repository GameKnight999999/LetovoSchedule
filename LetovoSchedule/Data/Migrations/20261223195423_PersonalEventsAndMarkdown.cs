using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LetovoSchedule.Data.Migrations;

/// <inheritdoc />
public partial class _20261223195423_PersonalEventsAndMarkdown : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Events_AspNetUsers_CreatedByUserId",
            table: "Events");

        migrationBuilder.DropIndex(
            name: "UX_Events_Title_StartsAt",
            table: "Events");

        migrationBuilder.RenameColumn(
            name: "CreatedByUserId",
            table: "Events",
            newName: "OwnerUserId");

        migrationBuilder.RenameIndex(
            name: "IX_Events_CreatedByUserId",
            table: "Events",
            newName: "IX_Events_OwnerUserId");

        migrationBuilder.AddColumn<int>(
            name: "Scope",
            table: "Events",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateIndex(
            name: "UX_Events_Personal_Owner_Title_StartsAt",
            table: "Events",
            columns: new[] { "OwnerUserId", "Title", "StartsAt" },
            unique: true,
            filter: "\"Scope\" = 1");

        migrationBuilder.CreateIndex(
            name: "UX_Events_School_Title_StartsAt",
            table: "Events",
            columns: new[] { "Title", "StartsAt" },
            unique: true,
            filter: "\"Scope\" = 0");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Events_Scope_Valid",
            table: "Events",
            sql: "\"Scope\" IN (0, 1)");

        migrationBuilder.AddForeignKey(
            name: "FK_Events_AspNetUsers_OwnerUserId",
            table: "Events",
            column: "OwnerUserId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Events_AspNetUsers_OwnerUserId",
            table: "Events");

        migrationBuilder.DropIndex(
            name: "UX_Events_Personal_Owner_Title_StartsAt",
            table: "Events");

        migrationBuilder.DropIndex(
            name: "UX_Events_School_Title_StartsAt",
            table: "Events");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Events_Scope_Valid",
            table: "Events");

        migrationBuilder.DropColumn(
            name: "Scope",
            table: "Events");

        migrationBuilder.RenameColumn(
            name: "OwnerUserId",
            table: "Events",
            newName: "CreatedByUserId");

        migrationBuilder.RenameIndex(
            name: "IX_Events_OwnerUserId",
            table: "Events",
            newName: "IX_Events_CreatedByUserId");

        migrationBuilder.CreateIndex(
            name: "UX_Events_Title_StartsAt",
            table: "Events",
            columns: new[] { "Title", "StartsAt" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Events_AspNetUsers_CreatedByUserId",
            table: "Events",
            column: "CreatedByUserId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }
}
