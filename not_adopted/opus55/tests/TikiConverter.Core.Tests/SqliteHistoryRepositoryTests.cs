using TikiConverter.Core.Data;
using TikiConverter.Core.Models;

namespace TikiConverter.Core.Tests;

public sealed class SqliteHistoryRepositoryTests : IAsyncLifetime
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"tiki_test_{Guid.NewGuid():N}.db3");
    private SqliteHistoryRepository _repo = null!;

    public Task InitializeAsync()
    {
        _repo = new SqliteHistoryRepository(_dbPath);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _repo.DisposeAsync();
        try { File.Delete(_dbPath); } catch (IOException) { /* 테스트 정리 실패는 무시 */ }
    }

    private static ConvertHistory Sample(string title = "주문 API 응답 데이터 변환") => new()
    {
        Title = title,
        Direction = ConvertDirection.JsonToXml,
        SourceText = "{\"a\":1}",
        ResultText = "<Root><a>1</a></Root>",
    };

    [Fact]
    public async Task Save_Insert_ThenGet()
    {
        var id = await _repo.SaveAsync(Sample());
        Assert.True(id > 0);

        var loaded = await _repo.GetAsync(id);
        Assert.NotNull(loaded);
        Assert.Equal("주문 API 응답 데이터 변환", loaded!.Title);
        Assert.Equal(ConvertDirection.JsonToXml, loaded.Direction);
        Assert.Equal(DataFormat.Xml, loaded.ResultFormat);
        Assert.True(loaded.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task Save_ExistingId_Updates_KeepsCreatedAt()
    {
        var item = Sample();
        var id = await _repo.SaveAsync(item);
        var created = (await _repo.GetAsync(id))!.CreatedAt;

        item.Title = "수정됨";
        await _repo.SaveAsync(item);

        Assert.Equal(1, await _repo.CountAsync());
        var loaded = await _repo.GetAsync(id);
        Assert.Equal("수정됨", loaded!.Title);
        Assert.Equal(created, loaded.CreatedAt);
    }

    [Fact]
    public async Task GetAll_FiltersByKeyword_NewestFirst()
    {
        await _repo.SaveAsync(Sample("alpha"));
        await Task.Delay(5);
        await _repo.SaveAsync(Sample("beta"));
        await Task.Delay(5);
        await _repo.SaveAsync(Sample("alphabet"));

        var all = await _repo.GetAllAsync();
        Assert.Equal(["alphabet", "beta", "alpha"], all.Select(h => h.Title));

        var filtered = await _repo.GetAllAsync("alpha");
        Assert.Equal(2, filtered.Count);
    }

    [Fact]
    public async Task Delete_RemovesRow()
    {
        var id = await _repo.SaveAsync(Sample());
        Assert.True(await _repo.DeleteAsync(id));
        Assert.Null(await _repo.GetAsync(id));
        Assert.False(await _repo.DeleteAsync(id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Save_EmptyTitle_Throws(string title) =>
        await Assert.ThrowsAsync<ArgumentException>(() => _repo.SaveAsync(Sample(title)));

    [Fact]
    public async Task Save_TooLongTitle_Throws() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _repo.SaveAsync(Sample(new string('가', 201))));
}
