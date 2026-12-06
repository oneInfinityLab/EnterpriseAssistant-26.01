using System;
using EnterpriseAssistant.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseAssistant.Infrastructure.Data.Migrations;

[DbContext(typeof(EnterpriseAssistantDbContext))]
[Migration("20261206171500_InitialCreate")]
public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ActivityLogs",
            columns: table => new
            {
                Id = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                Message = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ActivityLogs", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AzureVmActions",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                VmName = table.Column<string>(type: "TEXT", nullable: false),
                ResourceGroup = table.Column<string>(type: "TEXT", nullable: false),
                Action = table.Column<string>(type: "TEXT", nullable: false),
                Status = table.Column<string>(type: "TEXT", nullable: false),
                Justification = table.Column<string>(type: "TEXT", nullable: false),
                RequestedById = table.Column<string>(type: "TEXT", nullable: false),
                RequestedBy = table.Column<string>(type: "TEXT", nullable: false),
                RequestedDate = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AzureVmActions", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Issues",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                Title = table.Column<string>(type: "TEXT", nullable: false),
                Description = table.Column<string>(type: "TEXT", nullable: false),
                Priority = table.Column<string>(type: "TEXT", nullable: false),
                Status = table.Column<string>(type: "TEXT", nullable: false),
                CreatedById = table.Column<string>(type: "TEXT", nullable: false),
                CreatedBy = table.Column<string>(type: "TEXT", nullable: false),
                CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Issues", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Pocs",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                Title = table.Column<string>(type: "TEXT", nullable: false),
                Customer = table.Column<string>(type: "TEXT", nullable: false),
                BusinessJustification = table.Column<string>(type: "TEXT", nullable: false),
                Status = table.Column<string>(type: "TEXT", nullable: false),
                RequestedById = table.Column<string>(type: "TEXT", nullable: false),
                RequestedBy = table.Column<string>(type: "TEXT", nullable: false),
                RequestedDate = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Pocs", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "WeekendExclusions",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                ChangeRequest = table.Column<string>(type: "TEXT", nullable: false),
                ApplicationName = table.Column<string>(type: "TEXT", nullable: false),
                WeekendDate = table.Column<string>(type: "TEXT", nullable: false),
                Justification = table.Column<string>(type: "TEXT", nullable: false),
                Status = table.Column<string>(type: "TEXT", nullable: false),
                RequestedById = table.Column<string>(type: "TEXT", nullable: false),
                RequestedBy = table.Column<string>(type: "TEXT", nullable: false),
                RequestedDate = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WeekendExclusions", x => x.Id);
            });

        migrationBuilder.CreateIndex("IX_ActivityLogs_Timestamp", "ActivityLogs", "Timestamp");
        migrationBuilder.CreateIndex("IX_AzureVmActions_RequestedById", "AzureVmActions", "RequestedById");
        migrationBuilder.CreateIndex("IX_AzureVmActions_RequestedDate", "AzureVmActions", "RequestedDate");
        migrationBuilder.CreateIndex("IX_Issues_CreatedById", "Issues", "CreatedById");
        migrationBuilder.CreateIndex("IX_Issues_CreatedDate", "Issues", "CreatedDate");
        migrationBuilder.CreateIndex("IX_Pocs_RequestedById", "Pocs", "RequestedById");
        migrationBuilder.CreateIndex("IX_Pocs_RequestedDate", "Pocs", "RequestedDate");
        migrationBuilder.CreateIndex("IX_WeekendExclusions_RequestedById", "WeekendExclusions", "RequestedById");
        migrationBuilder.CreateIndex("IX_WeekendExclusions_RequestedDate", "WeekendExclusions", "RequestedDate");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ActivityLogs");
        migrationBuilder.DropTable(name: "AzureVmActions");
        migrationBuilder.DropTable(name: "Issues");
        migrationBuilder.DropTable(name: "Pocs");
        migrationBuilder.DropTable(name: "WeekendExclusions");
    }
}
