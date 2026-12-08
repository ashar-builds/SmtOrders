using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmtOrders.Api.Domain;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Common.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public const string BoardLinkTable = "OrderBoards";

    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Id).ValueGeneratedNever();
        builder.Property(order => order.Description).IsRequired().HasMaxLength(DomainRules.DescriptionMaxLength);
        builder.Property(order => order.OrderDate).IsRequired();
        builder.HasIndex(order => new { order.OrderDate, order.Id });
        builder.HasIndex(order => new { order.Description, order.Id });

        builder.HasMany(order => order.Boards)
            .WithMany(board => board.Orders)
            .UsingEntity<Dictionary<string, object>>(
                BoardLinkTable,
                boardSide => boardSide.HasOne<Board>().WithMany().HasForeignKey("BoardId").OnDelete(DeleteBehavior.Restrict),
                orderSide => orderSide.HasOne<Order>().WithMany().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade),
                link => link.HasKey("OrderId", "BoardId"));
    }
}
