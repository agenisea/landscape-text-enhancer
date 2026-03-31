using Microsoft.EntityFrameworkCore;
using LandscapeTextEnhancer.Core.Entities;

namespace LandscapeTextEnhancer.Infrastructure.Data;

public class EnhancerDbContext : DbContext
{
    public DbSet<Interaction> Interactions => Set<Interaction>();

    public EnhancerDbContext(DbContextOptions<EnhancerDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Interaction>();

        entity.ToTable("interactions");
        entity.HasKey(e => e.Id);

        // Explicit snake_case column mappings (EF Core defaults to PascalCase)
        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.RawText).HasColumnName("raw_text").IsRequired();
        entity.Property(e => e.EnhancedText).HasColumnName("enhanced_text");
        entity.Property(e => e.ErrorMessage).HasColumnName("error_message");
        entity.Property(e => e.Outcome).HasColumnName("outcome").HasConversion<string>().IsRequired();
        entity.Property(e => e.Model).HasColumnName("model");
        entity.Property(e => e.InputTokens).HasColumnName("input_tokens");
        entity.Property(e => e.OutputTokens).HasColumnName("output_tokens");
        entity.Property(e => e.LatencyMs).HasColumnName("latency_ms").IsRequired();
        entity.Property(e => e.CreatedAt).HasColumnName("created_at").IsRequired()
            .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

        entity.HasIndex(e => e.CreatedAt).IsDescending();
        entity.HasIndex(e => e.Outcome);
    }
}
