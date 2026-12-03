using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskFlow.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskCreator : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(name: "CreatedById", schema: "dbo", table: "Tasks", type: "uniqueidentifier", nullable: true);
            migrationBuilder.CreateIndex(name: "IX_Tasks_CreatedById", schema: "dbo", table: "Tasks", column: "CreatedById");
            migrationBuilder.AddForeignKey(name: "FK_Tasks_Users_CreatedById", schema: "dbo", table: "Tasks", column: "CreatedById", principalSchema: "dbo", principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_Tasks_Users_CreatedById", schema: "dbo", table: "Tasks");
            migrationBuilder.DropIndex(name: "IX_Tasks_CreatedById", schema: "dbo", table: "Tasks");
            migrationBuilder.DropColumn(name: "CreatedById", schema: "dbo", table: "Tasks");
        }
    }
}
