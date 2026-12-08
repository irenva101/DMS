using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DLMS.Tenants.Migrations
{
    /// <inheritdoc />
    public partial class user_password_hash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "password_hash",
                schema: "tenant",
                table: "users",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "password_hash",
                schema: "tenant",
                table: "users");
        }
    }
}
