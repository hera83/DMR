using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class DmrWorkerRunConfiguration : IEntityTypeConfiguration<DmrWorkerRun>
{
    public void Configure(EntityTypeBuilder<DmrWorkerRun> builder)
    {
        builder.Property(x => x.ErrorMessage).HasMaxLength(2000);
        builder.Property(x => x.Message).HasMaxLength(500);
        builder.Property(x => x.SourceFileName).HasMaxLength(260);
        builder.HasIndex(x => x.CompletedAt);
    }
}
