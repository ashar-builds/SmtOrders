using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmtOrders.Api.Domain;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Common.Persistence.Configurations;

internal sealed class BoardConfiguration : IEntityTypeConfiguration<Board>
{
    public const string ComponentLinkTable = "BoardComponents";

    public void Configure(EntityTypeBuilder<Board> builder)
    {
        builder.HasKey(board => board.Id);
        builder.Property(board => board.Id).ValueGeneratedNever();
        builder.Property(board => board.Description).IsRequired().HasMaxLength(DomainRules.DescriptionMaxLength);
        builder.HasIndex(board => new { board.Description, board.Id });
        builder.Property(board => board.Length).HasPrecision(DomainRules.DimensionPrecision, DomainRules.DimensionScale);
        builder.Property(board => board.Width).HasPrecision(DomainRules.DimensionPrecision, DomainRules.DimensionScale);

        builder.HasMany(board => board.Components)
            .WithMany(component => component.Boards)
            .UsingEntity<Dictionary<string, object>>(
                ComponentLinkTable,
                componentSide => componentSide.HasOne<Component>().WithMany().HasForeignKey("ComponentId").OnDelete(DeleteBehavior.Restrict),
                boardSide => boardSide.HasOne<Board>().WithMany().HasForeignKey("BoardId").OnDelete(DeleteBehavior.Cascade),
                link => link.HasKey("BoardId", "ComponentId"));
    }
}
