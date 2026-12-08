using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmtOrders.Api.Migrations;

/// <inheritdoc />
public partial class _20261208074045_AddListIndexes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_Orders_Description_Id",
            table: "Orders",
            columns: new[] { "Description", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_Orders_OrderDate_Id",
            table: "Orders",
            columns: new[] { "OrderDate", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_Components_Description_Id",
            table: "Components",
            columns: new[] { "Description", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_Boards_Description_Id",
            table: "Boards",
            columns: new[] { "Description", "Id" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Orders_Description_Id",
            table: "Orders");

        migrationBuilder.DropIndex(
            name: "IX_Orders_OrderDate_Id",
            table: "Orders");

        migrationBuilder.DropIndex(
            name: "IX_Components_Description_Id",
            table: "Components");

        migrationBuilder.DropIndex(
            name: "IX_Boards_Description_Id",
            table: "Boards");
    }
}
