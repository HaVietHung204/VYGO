using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChoThongMinh.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class AiNguoiBan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ClosesAt",
                table: "Stalls",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ShareLearning",
                table: "Stalls",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DamagedAt",
                table: "StallProducts",
                type: "datetime(6)",
                precision: 6,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Fresh",
                table: "StallProducts",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "PriceBefore",
                table: "StallProducts",
                type: "decimal(14,3)",
                precision: 14,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PriceBeforeAt",
                table: "StallProducts",
                type: "datetime(6)",
                precision: 6,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Fresh",
                table: "Categories",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            // Bốn nhóm hàng tươi có sẵn trong danh mục mẫu; món cũ theo nhóm của nó.
            migrationBuilder.Sql("update Categories set Fresh = 1 where Name in ('Rau, củ, quả', 'Trái cây', 'Thịt', 'Cá, hải sản')");
            migrationBuilder.Sql("update StallProducts p join Categories c on c.Id = p.CategoryId set p.Fresh = c.Fresh");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClosesAt",
                table: "Stalls");

            migrationBuilder.DropColumn(
                name: "ShareLearning",
                table: "Stalls");

            migrationBuilder.DropColumn(
                name: "DamagedAt",
                table: "StallProducts");

            migrationBuilder.DropColumn(
                name: "Fresh",
                table: "StallProducts");

            migrationBuilder.DropColumn(
                name: "PriceBefore",
                table: "StallProducts");

            migrationBuilder.DropColumn(
                name: "PriceBeforeAt",
                table: "StallProducts");

            migrationBuilder.DropColumn(
                name: "Fresh",
                table: "Categories");
        }
    }
}
