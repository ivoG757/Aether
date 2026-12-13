using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aether.Data.Migrations
{
    /// <inheritdoc />
    public partial class ImplementPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_TextChannels_TextChannelId",
                table: "Messages");

            migrationBuilder.DropForeignKey(
                name: "FK_VoiceChannels_Category_CategoryId",
                table: "VoiceChannels");

            migrationBuilder.DropTable(
                name: "TextChannels");

            migrationBuilder.DropIndex(
                name: "IX_Category_RealmId",
                table: "Category");

            migrationBuilder.DropPrimaryKey(
                name: "PK_VoiceChannels",
                table: "VoiceChannels");

            migrationBuilder.DropIndex(
                name: "IX_VoiceChannels_CategoryId",
                table: "VoiceChannels");

            migrationBuilder.RenameTable(
                name: "VoiceChannels",
                newName: "Channels");

            migrationBuilder.AddColumn<int>(
                name: "Permissions",
                table: "RealmRoles",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Category",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AddColumn<string>(
                name: "Discriminator",
                table: "Channels",
                type: "nvarchar(13)",
                maxLength: 13,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "RealmId",
                table: "Channels",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Category_RealmId_Id",
                table: "Category",
                columns: new[] { "RealmId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Channels_RealmId_Id",
                table: "Channels",
                columns: new[] { "RealmId", "Id" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_Channels",
                table: "Channels",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "ChannelPermissions",
                columns: table => new
                {
                    ChannelId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RealmId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AllowedPermissions = table.Column<int>(type: "int", nullable: false),
                    DeniedPermissions = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChannelPermissions", x => new { x.ChannelId, x.RoleId });
                    table.CheckConstraint("CK_ChannelPermissions_Allow_Deny_Disjoint", "([AllowedPermissions] & [DeniedPermissions]) = 0");
                    table.ForeignKey(
                        name: "FK_ChannelPermissions_Channels_RealmId_ChannelId",
                        columns: x => new { x.RealmId, x.ChannelId },
                        principalTable: "Channels",
                        principalColumns: new[] { "RealmId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ChannelPermissions_RealmRoles_RealmId_RoleId",
                        columns: x => new { x.RealmId, x.RoleId },
                        principalTable: "RealmRoles",
                        principalColumns: new[] { "RealmId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Channels_RealmId_CategoryId",
                table: "Channels",
                columns: new[] { "RealmId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_ChannelPermissions_RealmId_ChannelId",
                table: "ChannelPermissions",
                columns: new[] { "RealmId", "ChannelId" });

            migrationBuilder.CreateIndex(
                name: "IX_ChannelPermissions_RealmId_RoleId",
                table: "ChannelPermissions",
                columns: new[] { "RealmId", "RoleId" });

            migrationBuilder.AddForeignKey(
                name: "FK_Channels_Category_RealmId_CategoryId",
                table: "Channels",
                columns: new[] { "RealmId", "CategoryId" },
                principalTable: "Category",
                principalColumns: new[] { "RealmId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Channels_TextChannelId",
                table: "Messages",
                column: "TextChannelId",
                principalTable: "Channels",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Channels_Category_RealmId_CategoryId",
                table: "Channels");

            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Channels_TextChannelId",
                table: "Messages");

            migrationBuilder.DropTable(
                name: "ChannelPermissions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Category_RealmId_Id",
                table: "Category");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Channels_RealmId_Id",
                table: "Channels");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Channels",
                table: "Channels");

            migrationBuilder.DropIndex(
                name: "IX_Channels_RealmId_CategoryId",
                table: "Channels");

            migrationBuilder.DropColumn(
                name: "Permissions",
                table: "RealmRoles");

            migrationBuilder.DropColumn(
                name: "Discriminator",
                table: "Channels");

            migrationBuilder.DropColumn(
                name: "RealmId",
                table: "Channels");

            migrationBuilder.RenameTable(
                name: "Channels",
                newName: "VoiceChannels");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Category",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AddPrimaryKey(
                name: "PK_VoiceChannels",
                table: "VoiceChannels",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "TextChannels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Icon = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TextChannels", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TextChannels_Category_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Category",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Category_RealmId",
                table: "Category",
                column: "RealmId");

            migrationBuilder.CreateIndex(
                name: "IX_VoiceChannels_CategoryId",
                table: "VoiceChannels",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_TextChannels_CategoryId",
                table: "TextChannels",
                column: "CategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_TextChannels_TextChannelId",
                table: "Messages",
                column: "TextChannelId",
                principalTable: "TextChannels",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_VoiceChannels_Category_CategoryId",
                table: "VoiceChannels",
                column: "CategoryId",
                principalTable: "Category",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
