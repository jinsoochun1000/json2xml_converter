using TikiConverter.Core.Models;
using TikiConverter.Core.Services;

namespace TikiConverter.Tests;

public sealed class HistoryRepositoryTests : IDisposable
{
    private readonly string _dbPath;
    private readonly HistoryRepository _sut;

    public HistoryRepositoryTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"tiki_test_{Guid.NewGuid():N}.db3");
        _sut = new HistoryRepository(_dbPath);
    }

    [Fact]
    public async Task SaveGetSearchAndDelete_WorksEndToEnd()
    {
        var item = new ConvertHistoryItem
        {
            Title = "주문 API 응답 변환",
            Direction = "JSON → XML",
            RootElementName = "Order",
            SourceContent = """{"id":1}""",
            ResultContent = "<Order><id>1</id></Order>"
        };

        await _sut.SaveAsync(item);
        Assert.True(item.Id > 0);

        var all = await _sut.GetAllAsync();
        Assert.Single(all);
        Assert.Equal("주문 API 응답 변환", all[0].Title);

        var filtered = await _sut.GetAllAsync("주문");
        Assert.Single(filtered);

        var emptyFilter = await _sut.GetAllAsync("존재하지않음");
        Assert.Empty(emptyFilter);

        var loaded = await _sut.GetByIdAsync(item.Id);
        Assert.NotNull(loaded);
        Assert.Equal("<Order><id>1</id></Order>", loaded.ResultContent);

        await _sut.DeleteAsync(item.Id);
        var afterDelete = await _sut.GetAllAsync();
        Assert.Empty(afterDelete);
    }

    public void Dispose()
    {
        try
        {
            if (File.Exists(_dbPath))
                File.Delete(_dbPath);
        }
        catch
        {
            // Ignore SQLite file lock on test cleanup
        }
    }
}
