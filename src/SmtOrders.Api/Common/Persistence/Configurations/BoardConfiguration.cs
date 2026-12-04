using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Common.Persistence.Configurations;

internal sealed class BoardConfiguration : IEntityTypeConfiguration<Board>
{
    public void Configure(EntityTypeBuilder<Board> builder)
    {
        builder.HasKey(board => board.Id);
        builder.Property(board => board.Id).ValueGeneratedNever();
        builder.Property(board => board.Description).IsRequired().HasMaxLength(DomainRules.DescriptionMaxLength);
        builder.Property(board => board.Length).HasPrecision(DomainRules.DimensionPrecision, DomainRules.DimensionScale);
        builder.Property(board => board.Width).HasPrecision(DomainRules.DimensionPrecision, DomainRules.DimensionScale);

        builder.HasMany(board => board.Components)
            .WithOne(component => component.Board)
            .HasForeignKey(component => component.BoardId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
