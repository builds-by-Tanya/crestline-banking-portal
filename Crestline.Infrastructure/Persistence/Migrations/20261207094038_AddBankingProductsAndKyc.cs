using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crestline.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBankingProductsAndKyc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "banking_products",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    category = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    interest_rate_apr = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    min_annual_income = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    eligibility_notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    requires_requested_amount = table.Column<bool>(type: "boolean", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_banking_products", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "product_applications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    reference_number = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    banking_product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    requested_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    purpose = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "Submitted"),
                    submitted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_applications", x => x.id);
                    table.ForeignKey(
                        name: "FK_product_applications_banking_products_banking_product_id",
                        column: x => x.banking_product_id,
                        principalTable: "banking_products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_product_applications_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "kyc_documents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_application_id = table.Column<Guid>(type: "uuid", nullable: true),
                    document_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    original_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    content_type = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    file_size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    s3_bucket_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    s3_object_key = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "Pending"),
                    uploaded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kyc_documents", x => x.id);
                    table.ForeignKey(
                        name: "FK_kyc_documents_product_applications_product_application_id",
                        column: x => x.product_application_id,
                        principalTable: "product_applications",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_kyc_documents_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_banking_products_code",
                table: "banking_products",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_kyc_documents_product_application_id",
                table: "kyc_documents",
                column: "product_application_id");

            migrationBuilder.CreateIndex(
                name: "IX_kyc_documents_user_id",
                table: "kyc_documents",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_applications_banking_product_id",
                table: "product_applications",
                column: "banking_product_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_applications_reference_number",
                table: "product_applications",
                column: "reference_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_applications_user_id",
                table: "product_applications",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "kyc_documents");

            migrationBuilder.DropTable(
                name: "product_applications");

            migrationBuilder.DropTable(
                name: "banking_products");
        }
    }
}
