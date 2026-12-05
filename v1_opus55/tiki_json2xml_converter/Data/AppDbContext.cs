using tiki_json2xml_converter.Models;
using Microsoft.EntityFrameworkCore;

namespace tiki_json2xml_converter.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public const string DatabaseFileName = "tiki_json2xml.db";

    public DbSet<ConvertHistory> Histories => Set<ConvertHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ConvertHistory>(e =>
        {
            e.ToTable("ConvertHistory");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).IsRequired().HasMaxLength(ConvertHistory.TitleMaxLength);
            e.Property(x => x.Tags).HasMaxLength(ConvertHistory.TagsMaxLength);
            e.Property(x => x.Direction).HasConversion<int>();
            e.Property(x => x.SourceText).IsRequired();
            e.Property(x => x.ResultText).IsRequired();
            e.Property(x => x.OptionsJson).IsRequired();
            e.HasIndex(x => x.UpdatedAt).IsDescending().HasDatabaseName("IX_ConvertHistory_UpdatedAt_Desc");
            e.HasIndex(x => x.Title).HasDatabaseName("IX_ConvertHistory_Title");
        });
    }
}
