using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdminPanelRepoSharp.Migrations;

/// <inheritdoc />
public partial class _20261227180250_AddRelationshipsAndEmailUniqueness : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "Email",
            table: "Users",
            type: "TEXT",
            maxLength: 320,
            nullable: false,
            collation: "NOCASE",
            oldClrType: typeof(string),
            oldType: "TEXT");

        migrationBuilder.CreateIndex(
            name: "IX_EmailV_Token",
            table: "EmailV",
            column: "Token",
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_EmailV_Users_UserId",
            table: "EmailV",
            column: "UserId",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_EmailV_Users_UserId",
            table: "EmailV");

        migrationBuilder.DropIndex(
            name: "IX_EmailV_Token",
            table: "EmailV");

        migrationBuilder.AlterColumn<string>(
            name: "Email",
            table: "Users",
            type: "TEXT",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "TEXT",
            oldMaxLength: 320,
            oldCollation: "NOCASE");
    }
}
