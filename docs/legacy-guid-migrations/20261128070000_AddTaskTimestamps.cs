using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskFlow.DataAccess.Migrations;

[Microsoft.EntityFrameworkCore.Infrastructure.DbContext(typeof(TaskFlowDbContext))]
[Migration("20261128070000_AddTaskTimestamps")]
public partial class AddTaskTimestamps : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(name: "CreatedAt", schema: "dbo", table: "Tasks", type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()");
        migrationBuilder.AddColumn<DateTimeOffset>(name: "UpdatedAt", schema: "dbo", table: "Tasks", type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()");
        migrationBuilder.AddColumn<DateTimeOffset>(name: "CompletedAt", schema: "dbo", table: "Tasks", type: "datetimeoffset", nullable: true);
        migrationBuilder.CreateIndex(name: "IX_Tasks_CreatedAt", schema: "dbo", table: "Tasks", column: "CreatedAt");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Tasks_CreatedAt", schema: "dbo", table: "Tasks");
        migrationBuilder.DropColumn(name: "CreatedAt", schema: "dbo", table: "Tasks");
        migrationBuilder.DropColumn(name: "UpdatedAt", schema: "dbo", table: "Tasks");
        migrationBuilder.DropColumn(name: "CompletedAt", schema: "dbo", table: "Tasks");
    }
}
