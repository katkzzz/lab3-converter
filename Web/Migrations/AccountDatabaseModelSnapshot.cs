using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

[DbContext(typeof(AccountDatabase))]
sealed class AccountDatabaseModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "10.0.0");
        modelBuilder.HasAnnotation("Relational:MaxIdentifierLength", 63);
        modelBuilder.Entity("StoredAccount", entity =>
        {
            entity.Property<string>("Name").HasMaxLength(100).HasColumnType("character varying(100)");
            entity.Property<string>("Hash").IsRequired().HasColumnType("text");
            entity.Property<string>("Salt").IsRequired().HasColumnType("text");
            entity.Property<string>("Role").IsRequired().HasMaxLength(20).HasColumnType("character varying(20)");
            entity.Property<string[]>("Modules").IsRequired().HasColumnType("text[]");
            entity.HasKey("Name");
            entity.ToTable("Accounts");
        });
    }
}
