using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> opt) : base(opt) { }

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<TxRecord> Transactions => Set<TxRecord>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Account>(e =>
        {
            e.HasIndex(x => x.Number).IsUnique();
            e.Property(x => x.Balance).HasColumnType("numeric(18,2)");
        });

        mb.Entity<TxRecord>(e =>
        {
            e.Property(x => x.Amount).HasColumnType("numeric(18,2)");
            e.Property(x => x.OldBalanceOrg).HasColumnType("numeric(18,2)");
            e.Property(x => x.NewBalanceOrg).HasColumnType("numeric(18,2)");
            e.Property(x => x.OldBalanceDest).HasColumnType("numeric(18,2)");
            e.Property(x => x.NewBalanceDest).HasColumnType("numeric(18,2)");
            e.HasIndex(x => x.Step);
            e.HasIndex(x => x.NameOrig);
            e.HasIndex(x => x.NameDest);
            e.HasIndex(x => x.CreatedAt);
        });
    }
}