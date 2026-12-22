using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DragonsKeep.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "rules");

            migrationBuilder.CreateTable(
                name: "ruleset_versions",
                schema: "rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    source = table.Column<string>(type: "text", nullable: false),
                    snapshot = table.Column<string>(type: "text", nullable: false),
                    checksum = table.Column<string>(type: "text", nullable: false),
                    attribution = table.Column<string>(type: "text", nullable: false),
                    imported_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ruleset_versions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "backgrounds",
                schema: "rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ruleset_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    data = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_backgrounds", x => x.id);
                    table.ForeignKey(
                        name: "fk_backgrounds_ruleset_versions_ruleset_version_id",
                        column: x => x.ruleset_version_id,
                        principalSchema: "rules",
                        principalTable: "ruleset_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "classes",
                schema: "rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ruleset_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    data = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_classes", x => x.id);
                    table.ForeignKey(
                        name: "fk_classes_ruleset_versions_ruleset_version_id",
                        column: x => x.ruleset_version_id,
                        principalSchema: "rules",
                        principalTable: "ruleset_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "conditions",
                schema: "rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ruleset_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    data = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_conditions", x => x.id);
                    table.ForeignKey(
                        name: "fk_conditions_ruleset_versions_ruleset_version_id",
                        column: x => x.ruleset_version_id,
                        principalSchema: "rules",
                        principalTable: "ruleset_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "feats",
                schema: "rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    category = table.Column<string>(type: "text", nullable: false),
                    ruleset_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    data = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_feats", x => x.id);
                    table.CheckConstraint("ck_feats_category", "category IN ('origin', 'general', 'fightingStyle', 'epicBoon')");
                    table.ForeignKey(
                        name: "fk_feats_ruleset_versions_ruleset_version_id",
                        column: x => x.ruleset_version_id,
                        principalSchema: "rules",
                        principalTable: "ruleset_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "items",
                schema: "rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    category = table.Column<string>(type: "text", nullable: false),
                    ruleset_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    data = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_items_ruleset_versions_ruleset_version_id",
                        column: x => x.ruleset_version_id,
                        principalSchema: "rules",
                        principalTable: "ruleset_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "languages",
                schema: "rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ruleset_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    data = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_languages", x => x.id);
                    table.ForeignKey(
                        name: "fk_languages_ruleset_versions_ruleset_version_id",
                        column: x => x.ruleset_version_id,
                        principalSchema: "rules",
                        principalTable: "ruleset_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "skills",
                schema: "rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ruleset_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    data = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_skills", x => x.id);
                    table.ForeignKey(
                        name: "fk_skills_ruleset_versions_ruleset_version_id",
                        column: x => x.ruleset_version_id,
                        principalSchema: "rules",
                        principalTable: "ruleset_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "species",
                schema: "rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ruleset_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    data = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_species", x => x.id);
                    table.ForeignKey(
                        name: "fk_species_ruleset_versions_ruleset_version_id",
                        column: x => x.ruleset_version_id,
                        principalSchema: "rules",
                        principalTable: "ruleset_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "spells",
                schema: "rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    level = table.Column<short>(type: "smallint", nullable: false),
                    school = table.Column<string>(type: "text", nullable: false),
                    class_slugs = table.Column<List<string>>(type: "text[]", nullable: false),
                    ruleset_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    data = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_spells", x => x.id);
                    table.CheckConstraint("ck_spells_level", "level BETWEEN 0 AND 9");
                    table.ForeignKey(
                        name: "fk_spells_ruleset_versions_ruleset_version_id",
                        column: x => x.ruleset_version_id,
                        principalSchema: "rules",
                        principalTable: "ruleset_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_backgrounds_ruleset_version_id_slug",
                schema: "rules",
                table: "backgrounds",
                columns: new[] { "ruleset_version_id", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_classes_ruleset_version_id_slug",
                schema: "rules",
                table: "classes",
                columns: new[] { "ruleset_version_id", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_conditions_ruleset_version_id_slug",
                schema: "rules",
                table: "conditions",
                columns: new[] { "ruleset_version_id", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_feats_ruleset_version_id_slug",
                schema: "rules",
                table: "feats",
                columns: new[] { "ruleset_version_id", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_items_ruleset_version_id_slug",
                schema: "rules",
                table: "items",
                columns: new[] { "ruleset_version_id", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_languages_ruleset_version_id_slug",
                schema: "rules",
                table: "languages",
                columns: new[] { "ruleset_version_id", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ruleset_versions_checksum",
                schema: "rules",
                table: "ruleset_versions",
                column: "checksum",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_skills_ruleset_version_id_slug",
                schema: "rules",
                table: "skills",
                columns: new[] { "ruleset_version_id", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_species_ruleset_version_id_slug",
                schema: "rules",
                table: "species",
                columns: new[] { "ruleset_version_id", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_spells_ruleset_version_id_slug",
                schema: "rules",
                table: "spells",
                columns: new[] { "ruleset_version_id", "slug" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "backgrounds",
                schema: "rules");

            migrationBuilder.DropTable(
                name: "classes",
                schema: "rules");

            migrationBuilder.DropTable(
                name: "conditions",
                schema: "rules");

            migrationBuilder.DropTable(
                name: "feats",
                schema: "rules");

            migrationBuilder.DropTable(
                name: "items",
                schema: "rules");

            migrationBuilder.DropTable(
                name: "languages",
                schema: "rules");

            migrationBuilder.DropTable(
                name: "skills",
                schema: "rules");

            migrationBuilder.DropTable(
                name: "species",
                schema: "rules");

            migrationBuilder.DropTable(
                name: "spells",
                schema: "rules");

            migrationBuilder.DropTable(
                name: "ruleset_versions",
                schema: "rules");
        }
    }
}
