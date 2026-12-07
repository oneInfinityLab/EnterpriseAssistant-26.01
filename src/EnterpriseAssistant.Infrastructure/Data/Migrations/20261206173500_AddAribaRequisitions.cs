using System;
using EnterpriseAssistant.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseAssistant.Infrastructure.Data.Migrations;

[DbContext(typeof(EnterpriseAssistantDbContext))]
[Migration("20261206173500_AddAribaRequisitions")]
public partial class AddAribaRequisitions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AribaRequisitions",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                ItemDescription = table.Column<string>(type: "TEXT", nullable: false),
                Vendor = table.Column<string>(type: "TEXT", nullable: false),
                EstimatedCost = table.Column<decimal>(type: "TEXT", nullable: false),
                CostCenter = table.Column<string>(type: "TEXT", nullable: false),
                Justification = table.Column<string>(type: "TEXT", nullable: false),
                Status = table.Column<string>(type: "TEXT", nullable: false),
                RequestedById = table.Column<string>(type: "TEXT", nullable: false),
                RequestedBy = table.Column<string>(type: "TEXT", nullable: false),
                RequestedDate = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AribaRequisitions", x => x.Id);
            });

        migrationBuilder.CreateIndex("IX_AribaRequisitions_RequestedById", "AribaRequisitions", "RequestedById");
        migrationBuilder.CreateIndex("IX_AribaRequisitions_RequestedDate", "AribaRequisitions", "RequestedDate");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "AribaRequisitions");
    }
}
