using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DragonsKeep.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LinkCampaignsToRulesets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_campaigns_ruleset_version_id",
                schema: "campaign",
                table: "campaigns",
                column: "ruleset_version_id");

            migrationBuilder.AddForeignKey(
                name: "fk_campaigns_ruleset_versions_ruleset_version_id",
                schema: "campaign",
                table: "campaigns",
                column: "ruleset_version_id",
                principalSchema: "rules",
                principalTable: "ruleset_versions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_campaigns_ruleset_versions_ruleset_version_id",
                schema: "campaign",
                table: "campaigns");

            migrationBuilder.DropIndex(
                name: "ix_campaigns_ruleset_version_id",
                schema: "campaign",
                table: "campaigns");
        }
    }
}
