using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChoThongMinh.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class GiaVonLucBan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "UnitCost",
                table: "SaleItems",
                type: "decimal(14,3)",
                precision: 14,
                scale: 3,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UnitCost",
                table: "SaleItems");
        }
    }
}
