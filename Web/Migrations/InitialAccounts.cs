using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

[DbContext(typeof(AccountDatabase))]
[Migration("202612170001_InitialAccounts")]
sealed class InitialAccounts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("Accounts", columns: table => new
        {
            Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
            Hash = table.Column<string>(type: "text", nullable: false),
            Salt = table.Column<string>(type: "text", nullable: false),
            Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
            Modules = table.Column<string[]>(type: "text[]", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_Accounts", item => item.Name));
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("Accounts");
}
