using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Common.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Id).ValueGeneratedNever();
        builder.Property(order => order.Description).IsRequired().HasMaxLength(DomainRules.DescriptionMaxLength);
        builder.Property(order => order.OrderDate).IsRequired();

        builder.HasMany(order => order.Boards)
            .WithOne(board => board.Order)
            .HasForeignKey(board => board.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
