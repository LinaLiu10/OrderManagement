using Microsoft.EntityFrameworkCore.Migrations;

namespace OrderManagement.Infrastructure.Migrations;

public partial class InitialProducts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Products",
            columns: table => new
            {
                Id = table.Column<int>("INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                Code = table.Column<string>("TEXT", nullable: false),
                Name = table.Column<string>("TEXT", nullable: false),
                Price = table.Column<decimal>("TEXT", nullable: false),
                Stock = table.Column<int>("INTEGER", nullable: false),
                IsActive = table.Column<bool>("INTEGER", nullable: false),
                CreatedAt = table.Column<DateTime>("TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>("TEXT", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_Products", p => p.Id));

        migrationBuilder.CreateIndex("IX_Products_Code", "Products", "Code", unique: true);
        migrationBuilder.InsertData(
            table: "Products",
            columns: new[] { "Code", "Name", "Price", "Stock", "IsActive", "CreatedAt" },
            values: new object[,]
            {
                { "KB-001", "無線鍵盤", 990m, 12, true, new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc) },
                { "MS-002", "旅行滑鼠", 450m, 0, false, new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc) }
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("Products");
}
