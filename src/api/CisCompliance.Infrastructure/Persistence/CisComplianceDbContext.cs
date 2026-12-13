using CisCompliance.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace CisCompliance.Infrastructure.Persistence;

// Summary:
// Uses EntityFrameworkCore to map out the database (which tables exists & their rules)
// EF uses this file to turn C# objects into SQL, the codebase has no SQL.
// The tables in SQL Server only change when a migration runs by calling:
//  '''dotnet ef migrations add SomeName'''

public sealed class CisComplianceDbContext : DbContext
{
    public CisComplianceDbContext(DbContextOptions<CisComplianceDbContext> options) : base(options)
    {
    }

    // There's an invoice table and you can query it
    public DbSet<InvoiceEntity> Invoices => Set<InvoiceEntity>();

    // EF's rules:
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InvoiceEntity>(e =>
        {
            e.HasKey(i => i.InvoiceId);                                             // InvoiceId is the key
            e.Property(i => i.InvoiceId).HasMaxLength(64);                          // Max Char length
            e.HasMany(i => i.LineItems).WithOne(l => l.Invoice)                     // Link invoice lines to invoice
                .HasForeignKey(l => l.InvoiceId).OnDelete(DeleteBehavior.Cascade);  // (deleting invoice deletes lines)
        });

        modelBuilder.Entity<InvoiceLineEntity>(e =>
        {
            e.HasKey(l => l.Id);
            e.HasIndex(l => new { l.InvoiceId, l.LineId }).IsUnique();

            // Explicit precision: without it, EF Core warns that decimal
            // values could be silently truncated. 18,2 comfortably covers
            // any realistic invoice line amount in pounds and pence.
            e.Property(l => l.AmountGbp).HasPrecision(18, 2);

            // Stored as readable text (e.g. "Construction"), not a raw int,
            // this is a compliance tool a reviewer may plausibly open
            // directly in SSMS. Independent of the JsonStringEnumConverter
            // on these same enums, that one only governs the HTTP JSON
            // boundary, this one only governs the SQL column, no conflict.
            e.Property(l => l.PredictedLabel).HasConversion<string>().HasMaxLength(20);
            e.Property(l => l.PredictedConfidence).HasConversion<string>().HasMaxLength(10);
            e.Property(l => l.EffectiveLabel).HasConversion<string>().HasMaxLength(20);

            // Citations belong to their line linked by a hidden InvoiceLineEntityId column
            e.OwnsMany(l => l.Citations, c =>
            {
                c.WithOwner().HasForeignKey("InvoiceLineEntityId");
                c.Property(x => x.RuleId).HasMaxLength(32);
            });
        });
    }
}
