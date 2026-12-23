using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace LetovoSchedule.Data.Migrations;

/// <inheritdoc />
public partial class _20261223121618_UpgradeLevel7 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AuthorUserId",
            table: "Feedbacks",
            type: "character varying(450)",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            table: "Events",
            type: "character varying(4000)",
            maxLength: 4000,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AddColumn<string>(
            name: "CreatedByUserId",
            table: "Events",
            type: "character varying(450)",
            maxLength: 450,
            nullable: true);

        // Существующие мероприятия (из начального наполнения) привязываем к администратору,
        // а если пользователей ещё нет — удаляем, их заново создаст DbSeeder после миграций.
        migrationBuilder.Sql("""
            UPDATE "Events"
            SET "CreatedByUserId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'admin@letovoschedule.local' LIMIT 1)
            WHERE "CreatedByUserId" IS NULL;
            DELETE FROM "Events" WHERE "CreatedByUserId" IS NULL;
            """);

        migrationBuilder.AlterColumn<string>(
            name: "CreatedByUserId",
            table: "Events",
            type: "character varying(450)",
            maxLength: 450,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(450)",
            oldMaxLength: 450,
            oldNullable: true);

        migrationBuilder.AddColumn<uint>(
            name: "xmin",
            table: "Events",
            type: "xid",
            rowVersion: true,
            nullable: false,
            defaultValue: 0u);

        migrationBuilder.CreateTable(
            name: "EventRegistrations",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                EventId = table.Column<int>(type: "integer", nullable: false),
                UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                RegisteredAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EventRegistrations", x => x.Id);
                table.ForeignKey(
                    name: "FK_EventRegistrations_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_EventRegistrations_Events_EventId",
                    column: x => x.EventId,
                    principalTable: "Events",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Feedbacks_AuthorUserId",
            table: "Feedbacks",
            column: "AuthorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Feedbacks_CreatedAt",
            table: "Feedbacks",
            column: "CreatedAt");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Feedbacks_Message_NotEmpty",
            table: "Feedbacks",
            sql: "length(btrim(\"Message\")) > 0");

        migrationBuilder.CreateIndex(
            name: "IX_Events_CreatedByUserId",
            table: "Events",
            column: "CreatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Events_StartsAt",
            table: "Events",
            column: "StartsAt");

        migrationBuilder.CreateIndex(
            name: "UX_Events_Title_StartsAt",
            table: "Events",
            columns: new[] { "Title", "StartsAt" },
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "CK_Events_Description_NotEmpty",
            table: "Events",
            sql: "length(btrim(\"Description\")) > 0");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Events_Title_Length",
            table: "Events",
            sql: "char_length(\"Title\") <= 200");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Events_Title_NotEmpty",
            table: "Events",
            sql: "length(btrim(\"Title\")) > 0");

        migrationBuilder.CreateIndex(
            name: "IX_EventRegistrations_UserId",
            table: "EventRegistrations",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "UX_EventRegistrations_Event_User",
            table: "EventRegistrations",
            columns: new[] { "EventId", "UserId" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Events_AspNetUsers_CreatedByUserId",
            table: "Events",
            column: "CreatedByUserId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Events_AspNetUsers_CreatedByUserId",
            table: "Events");

        migrationBuilder.DropTable(
            name: "EventRegistrations");

        migrationBuilder.DropIndex(
            name: "IX_Feedbacks_AuthorUserId",
            table: "Feedbacks");

        migrationBuilder.DropIndex(
            name: "IX_Feedbacks_CreatedAt",
            table: "Feedbacks");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Feedbacks_Message_NotEmpty",
            table: "Feedbacks");

        migrationBuilder.DropIndex(
            name: "IX_Events_CreatedByUserId",
            table: "Events");

        migrationBuilder.DropIndex(
            name: "IX_Events_StartsAt",
            table: "Events");

        migrationBuilder.DropIndex(
            name: "UX_Events_Title_StartsAt",
            table: "Events");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Events_Description_NotEmpty",
            table: "Events");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Events_Title_Length",
            table: "Events");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Events_Title_NotEmpty",
            table: "Events");

        migrationBuilder.DropColumn(
            name: "AuthorUserId",
            table: "Feedbacks");

        migrationBuilder.DropColumn(
            name: "CreatedByUserId",
            table: "Events");

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            table: "Events",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(4000)",
            oldMaxLength: 4000);
    }
}
