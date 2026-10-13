using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class DmrDatasetConfiguration : IEntityTypeConfiguration<DmrDataset>
{
    public void Configure(EntityTypeBuilder<DmrDataset> builder)
    {
        builder.Property(x => x.SourceFileName).HasMaxLength(260);
        builder.Property(x => x.DatabaseFileName).HasMaxLength(260);

        // "The current dataset" is always the newest row by CreatedAt.
        builder.HasIndex(x => x.CreatedAt);

        // Two rows must never point at the same file, or pruning one would delete the file the other uses.
        builder.HasIndex(x => x.DatabaseFileName).IsUnique();
    }
}
