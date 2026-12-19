using Microsoft.EntityFrameworkCore;

sealed class AccountDatabase(DbContextOptions<AccountDatabase> options) : DbContext(options)
{
    public DbSet<StoredAccount> Accounts => Set<StoredAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var account = modelBuilder.Entity<StoredAccount>();
        account.ToTable("Accounts");
        account.HasKey(item => item.Name);
        account.Property(item => item.Name).HasMaxLength(100);
        account.Property(item => item.Hash).IsRequired();
        account.Property(item => item.Salt).IsRequired();
        account.Property(item => item.Role).HasMaxLength(20).IsRequired();
        account.Property(item => item.Modules).HasColumnType("text[]").IsRequired();
    }
}

sealed class StoredAccount
{
    public string Name { get; set; } = "";
    public string Hash { get; set; } = "";
    public string Salt { get; set; } = "";
    public string Role { get; set; } = "User";
    public string[] Modules { get; set; } = [];
    public Account ToAccount() => new(Name, Hash, Salt, Role, Modules);
    public static StoredAccount From(Account account) => new()
    {
        Name = account.Name,
        Hash = account.Hash,
        Salt = account.Salt,
        Role = account.Role,
        Modules = account.Modules
    };
}
