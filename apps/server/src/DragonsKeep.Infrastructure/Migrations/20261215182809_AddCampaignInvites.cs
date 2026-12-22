using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DragonsKeep.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignInvites : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "campaign_invites",
                schema: "campaign",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    campaign_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_campaign_invites", x => x.id);
                    table.ForeignKey(
                        name: "fk_campaign_invites_campaigns_campaign_id",
                        column: x => x.campaign_id,
                        principalSchema: "campaign",
                        principalTable: "campaigns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_campaign_invites_users_created_by",
                        column: x => x.created_by,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_campaign_invites_campaign_id",
                schema: "campaign",
                table: "campaign_invites",
                column: "campaign_id");

            migrationBuilder.CreateIndex(
                name: "ix_campaign_invites_code",
                schema: "campaign",
                table: "campaign_invites",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_campaign_invites_created_by",
                schema: "campaign",
                table: "campaign_invites",
                column: "created_by");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "campaign_invites",
                schema: "campaign");
        }
    }
}
