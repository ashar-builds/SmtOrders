using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmtOrders.Api.Migrations;

/// <inheritdoc />
public partial class _20261204122328_ReusableBoardsAndComponents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "BoardComponents",
            columns: table => new
            {
                BoardId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ComponentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BoardComponents", x => new { x.BoardId, x.ComponentId });
                table.ForeignKey(
                    name: "FK_BoardComponents_Boards_BoardId",
                    column: x => x.BoardId,
                    principalTable: "Boards",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_BoardComponents_Components_ComponentId",
                    column: x => x.ComponentId,
                    principalTable: "Components",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "OrderBoards",
            columns: table => new
            {
                OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BoardId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OrderBoards", x => new { x.OrderId, x.BoardId });
                table.ForeignKey(
                    name: "FK_OrderBoards_Boards_BoardId",
                    column: x => x.BoardId,
                    principalTable: "Boards",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_OrderBoards_Orders_OrderId",
                    column: x => x.OrderId,
                    principalTable: "Orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_BoardComponents_ComponentId",
            table: "BoardComponents",
            column: "ComponentId");

        migrationBuilder.CreateIndex(
            name: "IX_OrderBoards_BoardId",
            table: "OrderBoards",
            column: "BoardId");

        migrationBuilder.Sql("INSERT INTO OrderBoards (OrderId, BoardId) SELECT OrderId, Id FROM Boards");

        migrationBuilder.Sql("INSERT INTO BoardComponents (BoardId, ComponentId) SELECT BoardId, Id FROM Components");

        migrationBuilder.DropForeignKey(
            name: "FK_Boards_Orders_OrderId",
            table: "Boards");

        migrationBuilder.DropForeignKey(
            name: "FK_Components_Boards_BoardId",
            table: "Components");

        migrationBuilder.DropIndex(
            name: "IX_Components_BoardId",
            table: "Components");

        migrationBuilder.DropIndex(
            name: "IX_Boards_OrderId",
            table: "Boards");

        migrationBuilder.DropColumn(
            name: "BoardId",
            table: "Components");

        migrationBuilder.DropColumn(
            name: "OrderId",
            table: "Boards");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        throw new NotSupportedException(
            "This migration cannot be reverted: a board can now belong to several orders and a component to several boards, which the old single-parent columns cannot hold.");
    }
}
