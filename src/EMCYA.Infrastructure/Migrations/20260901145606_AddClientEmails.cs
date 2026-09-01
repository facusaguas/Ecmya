using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EMCYA.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddClientEmails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Arca",
                table: "clients",
                type: "character varying(13)",
                maxLength: 13,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "client_emails",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ClientId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_client_emails", x => x.Id);
                    table.ForeignKey(
                        name: "FK_client_emails_clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "reports",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    client_id = table.Column<int>(type: "integer", nullable: false),
                    report_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    month = table.Column<int>(type: "integer", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    f931_value = table.Column<decimal>(type: "numeric(15,2)", nullable: true),
                    sp_value = table.Column<decimal>(type: "numeric(15,2)", nullable: true),
                    soipa_value = table.Column<decimal>(type: "numeric(15,2)", nullable: true),
                    uthgra_value = table.Column<decimal>(type: "numeric(15,2)", nullable: true),
                    autonomos_value = table.Column<decimal>(type: "numeric(15,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reports", x => x.id);
                    table.ForeignKey(
                        name: "FK_reports_clients_client_id",
                        column: x => x.client_id,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "voucher_reports",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    client_id = table.Column<int>(type: "integer", nullable: false),
                    month = table.Column<int>(type: "integer", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "Nuevo"),
                    created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    total_images_uploaded = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    total_images_processed = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    processing_started_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    processing_completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    excel_file_path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    total_amount = table.Column<decimal>(type: "numeric(15,2)", nullable: true),
                    n8n_webhook_triggered = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    n8n_response_data = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_voucher_reports", x => x.id);
                    table.ForeignKey(
                        name: "FK_voucher_reports_clients_client_id",
                        column: x => x.client_id,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "report_files",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    report_id = table.Column<int>(type: "integer", nullable: false),
                    file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    extension = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    file_path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    uploaded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_report_files", x => x.id);
                    table.ForeignKey(
                        name: "FK_report_files_reports_report_id",
                        column: x => x.report_id,
                        principalTable: "reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "voucher_images",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    voucher_report_id = table.Column<int>(type: "integer", nullable: false),
                    file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    extension = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    file_path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    uploaded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ai_extracted_total = table.Column<decimal>(type: "numeric(15,2)", nullable: true),
                    ai_confidence = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    ai_extracted_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ai_extracted_vendor = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    ai_processing_error = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_voucher_images", x => x.id);
                    table.ForeignKey(
                        name: "FK_voucher_images_voucher_reports_voucher_report_id",
                        column: x => x.voucher_report_id,
                        principalTable: "voucher_reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_client_emails_ClientId_Email",
                table: "client_emails",
                columns: new[] { "ClientId", "Email" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_report_files_report_id",
                table: "report_files",
                column: "report_id");

            migrationBuilder.CreateIndex(
                name: "ix_report_files_uploaded_at",
                table: "report_files",
                column: "uploaded_at");

            migrationBuilder.CreateIndex(
                name: "ix_reports_client_id_year_month",
                table: "reports",
                columns: new[] { "client_id", "year", "month" });

            migrationBuilder.CreateIndex(
                name: "ix_reports_report_type",
                table: "reports",
                column: "report_type");

            migrationBuilder.CreateIndex(
                name: "ix_reports_status",
                table: "reports",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_voucher_images_report_id",
                table: "voucher_images",
                column: "voucher_report_id");

            migrationBuilder.CreateIndex(
                name: "ix_voucher_reports_client_id_year_month",
                table: "voucher_reports",
                columns: new[] { "client_id", "year", "month" });

            migrationBuilder.CreateIndex(
                name: "ix_voucher_reports_status",
                table: "voucher_reports",
                column: "status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "client_emails");

            migrationBuilder.DropTable(
                name: "report_files");

            migrationBuilder.DropTable(
                name: "voucher_images");

            migrationBuilder.DropTable(
                name: "reports");

            migrationBuilder.DropTable(
                name: "voucher_reports");

            migrationBuilder.DropColumn(
                name: "Arca",
                table: "clients");
        }
    }
}
