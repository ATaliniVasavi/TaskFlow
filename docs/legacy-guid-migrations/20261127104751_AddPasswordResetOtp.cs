using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskFlow.DataAccess.Migrations;

[Microsoft.EntityFrameworkCore.Infrastructure.DbContext(typeof(TaskFlowDbContext))]
[Migration("20261127104751_AddPasswordResetOtp")]
public partial class AddPasswordResetOtp : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(name: "PasswordResetOtps", schema: "dbo", columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            OtpHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            UsedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
            FailedAttempts = table.Column<int>(type: "int", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_PasswordResetOtps", x => x.Id);
            table.ForeignKey("FK_PasswordResetOtps_Users_UserId", x => x.UserId, "dbo", "Users", "Id", onDelete: ReferentialAction.Cascade);
        });
        migrationBuilder.CreateIndex(name: "IX_PasswordResetOtps_UserId_CreatedAt", schema: "dbo", table: "PasswordResetOtps", columns: new[] { "UserId", "CreatedAt" });
    }
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "PasswordResetOtps", schema: "dbo");
}
