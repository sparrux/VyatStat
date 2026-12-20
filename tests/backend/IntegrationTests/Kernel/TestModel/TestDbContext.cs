using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VyatStat.Kernel.Infrastructure.Persistence;

namespace VyatStat.IntegrationTests.Kernel.TestModel;

sealed class TestDbContext(DbContextOptions<TestDbContext> options) : ModuleDbContext(options)
{
    public const string SchemaName = "kernel_tests";

    public DbSet<Note> Notes => Set<Note>();

    public DbSet<NoteLogEntry> NoteLog => Set<NoteLogEntry>();

    protected override string Schema => SchemaName;
}

sealed class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> builder)
    {
        builder.Property(note => note.Title).HasMaxLength(100);
        builder.OwnsOne(note => note.Details, details => details.Property(item => item.Color).HasMaxLength(20));
    }
}

sealed class NoteLogEntryConfiguration : IEntityTypeConfiguration<NoteLogEntry>
{
    public void Configure(EntityTypeBuilder<NoteLogEntry> builder) =>
        builder.Property(entry => entry.Text).HasMaxLength(200);
}

// For dotnet ef: builds the same model as AddModuleDbContext, without a database.
sealed class TestDbContextFactory : IDesignTimeDbContextFactory<TestDbContext>
{
    public TestDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TestDbContext>();
        options.UseModuleDatabase(connectionString: null);

        return new TestDbContext(options.Options);
    }
}
