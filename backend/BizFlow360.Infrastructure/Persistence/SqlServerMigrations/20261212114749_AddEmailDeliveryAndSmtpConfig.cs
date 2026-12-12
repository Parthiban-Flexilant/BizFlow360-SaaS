using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BizFlow360.Infrastructure.Persistence.SqlServerMigrations
{
    /// <inheritdoc />
    public partial class AddEmailDeliveryAndSmtpConfig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SmtpPasswordProtected",
                table: "OrganizationSettings",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SmtpUseSsl",
                table: "OrganizationSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SmtpUsername",
                table: "OrganizationSettings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "EmailDeliveryLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipientEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    BodyPreview = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    AttachmentName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    RelatedModule = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    RelatedEntityId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ErrorMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SentAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailDeliveryLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmailDeliveryLogs_OrgId_SentAt",
                table: "EmailDeliveryLogs",
                columns: new[] { "OrganizationId", "SentAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmailDeliveryLogs");

            migrationBuilder.DropColumn(
                name: "SmtpPasswordProtected",
                table: "OrganizationSettings");

            migrationBuilder.DropColumn(
                name: "SmtpUseSsl",
                table: "OrganizationSettings");

            migrationBuilder.DropColumn(
                name: "SmtpUsername",
                table: "OrganizationSettings");
        }
    }
}
