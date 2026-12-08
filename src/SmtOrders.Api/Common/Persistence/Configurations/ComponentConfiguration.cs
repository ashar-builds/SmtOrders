using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmtOrders.Api.Domain;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Common.Persistence.Configurations;

internal sealed class ComponentConfiguration : IEntityTypeConfiguration<Component>
{
    public void Configure(EntityTypeBuilder<Component> builder)
    {
        builder.HasKey(component => component.Id);
        builder.Property(component => component.Id).ValueGeneratedNever();
        builder.Property(component => component.Description).IsRequired().HasMaxLength(DomainRules.DescriptionMaxLength);
        builder.Property(component => component.Quantity).IsRequired();
        builder.HasIndex(component => new { component.Description, component.Id });
    }
}
