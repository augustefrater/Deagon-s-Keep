using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DragonsKeep.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCharacters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "characters",
                schema: "campaign",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    campaign_id = table.Column<Guid>(type: "uuid", nullable: true),
                    ruleset_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    level = table.Column<short>(type: "smallint", nullable: false),
                    build = table.Column<string>(type: "jsonb", nullable: false),
                    state = table.Column<string>(type: "jsonb", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_characters", x => x.id);
                    table.CheckConstraint("ck_characters_hit_points", "state IS NULL OR ((state->'hp'->>'current')::int >= 0 AND (state->'hp'->>'temporary')::int >= 0)");
                    table.CheckConstraint("ck_characters_level", "level BETWEEN 1 AND 20");
                    table.CheckConstraint("ck_characters_ready_has_state", "status = 'draft' OR state IS NOT NULL");
                    table.CheckConstraint("ck_characters_status", "status IN ('draft', 'ready')");
                    table.ForeignKey(
                        name: "fk_characters_campaigns_campaign_id",
                        column: x => x.campaign_id,
                        principalSchema: "campaign",
                        principalTable: "campaigns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_characters_ruleset_versions_ruleset_version_id",
                        column: x => x.ruleset_version_id,
                        principalSchema: "rules",
                        principalTable: "ruleset_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_characters_users_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_characters_one_per_player_and_campaign",
                schema: "campaign",
                table: "characters",
                columns: new[] { "campaign_id", "owner_id" },
                unique: true,
                filter: "campaign_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_characters_owner_id",
                schema: "campaign",
                table: "characters",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "ix_characters_ruleset_version_id",
                schema: "campaign",
                table: "characters",
                column: "ruleset_version_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "characters",
                schema: "campaign");
        }
    }
}
