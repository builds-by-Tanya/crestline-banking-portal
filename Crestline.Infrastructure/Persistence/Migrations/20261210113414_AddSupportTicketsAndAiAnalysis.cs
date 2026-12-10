using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crestline.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSupportTicketsAndAiAnalysis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "support_tickets",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ticket_number = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    customer_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    assigned_agent_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_application_id = table.Column<Guid>(type: "uuid", nullable: true),
                    subject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    category = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    priority = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false, defaultValue: "Normal"),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "Open"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_support_tickets", x => x.id);
                    table.ForeignKey(
                        name: "FK_support_tickets_product_applications_product_application_id",
                        column: x => x.product_application_id,
                        principalTable: "product_applications",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_support_tickets_users_assigned_agent_user_id",
                        column: x => x.assigned_agent_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_support_tickets_users_customer_user_id",
                        column: x => x.customer_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ticket_ai_analyses",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    support_ticket_id = table.Column<Guid>(type: "uuid", nullable: false),
                    summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    sentiment = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    sentiment_positive_score = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    sentiment_negative_score = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    sentiment_neutral_score = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    sentiment_mixed_score = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    suggested_response = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    response_tone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    next_best_actions_json = table.Column<string>(type: "text", nullable: false),
                    model_provider = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    analyzed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ticket_ai_analyses", x => x.id);
                    table.ForeignKey(
                        name: "FK_ticket_ai_analyses_support_tickets_support_ticket_id",
                        column: x => x.support_ticket_id,
                        principalTable: "support_tickets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ticket_messages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    support_ticket_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sender_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sender_role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    body = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    is_internal_note = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ticket_messages", x => x.id);
                    table.ForeignKey(
                        name: "FK_ticket_messages_support_tickets_support_ticket_id",
                        column: x => x.support_ticket_id,
                        principalTable: "support_tickets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ticket_messages_users_sender_user_id",
                        column: x => x.sender_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_support_tickets_assigned_agent_user_id",
                table: "support_tickets",
                column: "assigned_agent_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_support_tickets_customer_user_id",
                table: "support_tickets",
                column: "customer_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_support_tickets_product_application_id",
                table: "support_tickets",
                column: "product_application_id");

            migrationBuilder.CreateIndex(
                name: "ix_support_tickets_status_priority_updated_at",
                table: "support_tickets",
                columns: new[] { "status", "priority", "updated_at" });

            migrationBuilder.CreateIndex(
                name: "ix_support_tickets_ticket_number",
                table: "support_tickets",
                column: "ticket_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ticket_ai_analyses_ticket_id",
                table: "ticket_ai_analyses",
                column: "support_ticket_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ticket_messages_sender_user_id",
                table: "ticket_messages",
                column: "sender_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_ticket_messages_ticket_created_at",
                table: "ticket_messages",
                columns: new[] { "support_ticket_id", "created_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ticket_ai_analyses");

            migrationBuilder.DropTable(
                name: "ticket_messages");

            migrationBuilder.DropTable(
                name: "support_tickets");
        }
    }
}
