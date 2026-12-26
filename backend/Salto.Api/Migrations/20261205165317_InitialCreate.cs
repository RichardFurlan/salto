using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salto.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "clicks",
                columns: table => new
                {
                    click_id = table.Column<Guid>(type: "uuid", nullable: false),
                    link_code = table.Column<string>(type: "char(7)", nullable: false),
                    clicked_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    referrer = table.Column<string>(type: "text", nullable: true),
                    user_agent = table.Column<string>(type: "text", nullable: true),
                    country = table.Column<string>(type: "char(2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clicks", x => x.click_id);
                });

            migrationBuilder.CreateTable(
                name: "links",
                columns: table => new
                {
                    code = table.Column<string>(type: "char(7)", nullable: false),
                    long_url = table.Column<string>(type: "text", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_links", x => x.code);
                    table.CheckConstraint("chk_code_format", "code ~ '^[0-9A-Za-z]{7}$'");
                });

            migrationBuilder.CreateTable(
                name: "link_stats",
                columns: table => new
                {
                    link_code = table.Column<string>(type: "char(7)", nullable: false),
                    total_clicks = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_link_stats", x => x.link_code);
                    table.ForeignKey(
                        name: "FK_link_stats_links_link_code",
                        column: x => x.link_code,
                        principalTable: "links",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_clicks_link_time",
                table: "clicks",
                columns: new[] { "link_code", "clicked_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_links_user_created",
                table: "links",
                columns: new[] { "user_id", "created_at" },
                descending: new[] { false, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "clicks");

            migrationBuilder.DropTable(
                name: "link_stats");

            migrationBuilder.DropTable(
                name: "links");
        }
    }
}

