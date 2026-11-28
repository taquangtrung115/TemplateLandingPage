using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePortal.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHrmBenefitProcessing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ApprovedAmount",
                schema: "hrm",
                table: "Requests",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BenefitPolicyId",
                schema: "hrm",
                table: "Requests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BenefitType",
                schema: "hrm",
                table: "Requests",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "ChildCount",
                schema: "hrm",
                table: "Requests",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "InsuranceReferenceSalary",
                schema: "hrm",
                table: "Requests",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsTaxExempt",
                schema: "hrm",
                table: "Requests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PayoutMode",
                schema: "hrm",
                table: "Requests",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "EmployeeHealth",
                schema: "hrm",
                table: "Payslips",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "EmployeeSocial",
                schema: "hrm",
                table: "Payslips",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "EmployeeUnemployment",
                schema: "hrm",
                table: "Payslips",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInsuranceSuspended",
                schema: "hrm",
                table: "Payslips",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "WelfarePay",
                schema: "hrm",
                table: "Payslips",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "BenefitPolicies",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    PayoutMode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsTaxExempt = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BenefitPolicies", x => x.Id);
                    table.UniqueConstraint("AK_BenefitPolicies_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_BenefitPolicies_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Requests_TenantId_BenefitPolicyId",
                schema: "hrm",
                table: "Requests",
                columns: new[] { "TenantId", "BenefitPolicyId" });

            migrationBuilder.CreateIndex(
                name: "IX_BenefitPolicies_TenantId_Code",
                schema: "hrm",
                table: "BenefitPolicies",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Requests_BenefitPolicies_TenantId_BenefitPolicyId",
                schema: "hrm",
                table: "Requests",
                columns: new[] { "TenantId", "BenefitPolicyId" },
                principalSchema: "hrm",
                principalTable: "BenefitPolicies",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("""ALTER TABLE hrm."BenefitPolicies" ENABLE ROW LEVEL SECURITY;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Requests_BenefitPolicies_TenantId_BenefitPolicyId",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropTable(
                name: "BenefitPolicies",
                schema: "hrm");

            migrationBuilder.DropIndex(
                name: "IX_Requests_TenantId_BenefitPolicyId",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "ApprovedAmount",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "BenefitPolicyId",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "BenefitType",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "ChildCount",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "InsuranceReferenceSalary",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "IsTaxExempt",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "PayoutMode",
                schema: "hrm",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "EmployeeHealth",
                schema: "hrm",
                table: "Payslips");

            migrationBuilder.DropColumn(
                name: "EmployeeSocial",
                schema: "hrm",
                table: "Payslips");

            migrationBuilder.DropColumn(
                name: "EmployeeUnemployment",
                schema: "hrm",
                table: "Payslips");

            migrationBuilder.DropColumn(
                name: "IsInsuranceSuspended",
                schema: "hrm",
                table: "Payslips");

            migrationBuilder.DropColumn(
                name: "WelfarePay",
                schema: "hrm",
                table: "Payslips");
        }
    }
}
