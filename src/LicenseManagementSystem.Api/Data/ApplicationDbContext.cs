using LicenseManagementSystem.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagementSystem.Api.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<SubscriptionPack> SubscriptionPacks => Set<SubscriptionPack>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<User>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Role).HasMaxLength(20);
        });

        builder.Entity<Customer>(e =>
        {
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User).WithOne(x => x.Customer).HasForeignKey<Customer>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SubscriptionPack>(e =>
        {
            e.HasIndex(x => x.Sku).IsUnique();
        });

        builder.Entity<Subscription>(e =>
        {
            e.HasOne(x => x.Customer).WithMany(x => x.Subscriptions).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Pack).WithMany(x => x.Subscriptions).HasForeignKey(x => x.PackId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.CustomerId);
            e.HasIndex(x => x.PackId);
            e.HasIndex(x => x.Status);
        });

        builder.Entity<ApiKey>(e =>
        {
            e.HasOne(x => x.Customer).WithMany(x => x.ApiKeys).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AuditLog>(e =>
        {
            e.HasIndex(x => x.Timestamp);
            e.HasIndex(x => x.ActorType);
            e.HasIndex(x => x.Action);
            e.Property(x => x.ActorType).HasMaxLength(20);
            e.Property(x => x.Action).HasMaxLength(100);
            e.Property(x => x.EntityType).HasMaxLength(50);
        });

        base.OnModelCreating(builder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is User u)
            {
                if (entry.State == EntityState.Modified)
                    u.UpdatedAt = DateTime.UtcNow;
            }
            else if (entry.Entity is Customer c)
            {
                if (entry.State == EntityState.Modified)
                    c.UpdatedAt = DateTime.UtcNow;
            }
            else if (entry.Entity is SubscriptionPack p)
            {
                if (entry.State == EntityState.Modified)
                    p.UpdatedAt = DateTime.UtcNow;
            }
            else if (entry.Entity is Subscription s)
            {
                if (entry.State == EntityState.Modified)
                    s.UpdatedAt = DateTime.UtcNow;
            }
        }
        return base.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Creates the AuditLogs table if it does not exist (for databases created before AuditLog was added).
    /// EnsureCreatedAsync does not add new tables to an existing database.
    /// </summary>
    public async Task EnsureAuditLogTableAsync(CancellationToken ct = default)
    {
        var provider = Database.ProviderName;
        if (provider?.Contains("Sqlite") == true)
        {
            await Database.ExecuteSqlRawAsync(
                @"CREATE TABLE IF NOT EXISTS AuditLogs (
                    Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    Timestamp TEXT NOT NULL,
                    ActorType TEXT NOT NULL,
                    ActorId INTEGER NULL,
                    Action TEXT NOT NULL,
                    EntityType TEXT NULL,
                    EntityId INTEGER NULL,
                    Details TEXT NULL,
                    IpAddress TEXT NULL
                );",
                ct);
            return;
        }
        if (provider?.Contains("SqlServer") == true)
        {
            var conn = Database.GetDbConnection();
            await conn.OpenAsync(ct);
            try
            {
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AuditLogs')
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Timestamp] datetime2 NOT NULL,
        [ActorType] nvarchar(20) NOT NULL,
        [ActorId] int NULL,
        [Action] nvarchar(100) NOT NULL,
        [EntityType] nvarchar(50) NULL,
        [EntityId] int NULL,
        [Details] nvarchar(max) NULL,
        [IpAddress] nvarchar(max) NULL
    );
    CREATE INDEX [IX_AuditLogs_Timestamp] ON [AuditLogs] ([Timestamp]);
    CREATE INDEX [IX_AuditLogs_ActorType] ON [AuditLogs] ([ActorType]);
    CREATE INDEX [IX_AuditLogs_Action] ON [AuditLogs] ([Action]);
END";
                await cmd.ExecuteNonQueryAsync(ct);
            }
            finally
            {
                await conn.CloseAsync();
            }
        }
    }
}
