using HelpDesk.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HelpDesk.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261216120000_AddAdminGoogleMailConnections")]
public partial class AddAdminGoogleMailConnections : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "GoogleEmail", table: "Users", type: "varchar(320)",
            maxLength: 320, nullable: true)
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.AddColumn<DateTime>(
            name: "GoogleConnectedAt", table: "Users", type: "datetime(6)", nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "GoogleRefreshTokenProtected", table: "Users", type: "varchar(4000)",
            maxLength: 4000, nullable: true)
            .Annotation("MySql:CharSet", "utf8mb4");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "GoogleEmail", table: "Users");
        migrationBuilder.DropColumn(name: "GoogleConnectedAt", table: "Users");
        migrationBuilder.DropColumn(name: "GoogleRefreshTokenProtected", table: "Users");
    }
}
