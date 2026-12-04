using SQLite;
using TikiConverter.Core.Models;
using TikiConverter.Core.Services.Interfaces;

namespace TikiConverter.Core.Services;

/// <summary>
/// sqlite-net-pcl 기반 로컬 SQLite 변환 히스토리 저장소
/// </summary>
public sealed class HistoryRepository : IHistoryRepository
{
    private readonly string _dbPath;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;
    private bool _initialized;

    public HistoryRepository(string dbPath)
    {
        if (string.IsNullOrWhiteSpace(dbPath))
            throw new ArgumentException("데이터베이스 경로가 비어 있습니다.", nameof(dbPath));

        _dbPath = dbPath;
    }

    public async Task InitializeAsync()
    {
        if (_initialized)
            return;

        await _initLock.WaitAsync();
        try
        {
            if (_initialized)
                return;

            var directory = Path.GetDirectoryName(_dbPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            _connection = new SQLiteAsyncConnection(_dbPath);
            await _connection.CreateTableAsync<ConvertHistoryItem>();
            _initialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task<List<ConvertHistoryItem>> GetAllAsync(string? searchKeyword = null)
    {
        await InitializeAsync();

        var query = _connection!.Table<ConvertHistoryItem>();
        if (!string.IsNullOrWhiteSpace(searchKeyword))
        {
            var keyword = searchKeyword.Trim();
            query = query.Where(x => x.Title.Contains(keyword) || x.Direction.Contains(keyword));
        }

        return await query.OrderByDescending(x => x.CreatedAt).ToListAsync();
    }

    public async Task<ConvertHistoryItem?> GetByIdAsync(int id)
    {
        await InitializeAsync();
        return await _connection!.FindAsync<ConvertHistoryItem>(id);
    }

    public async Task<int> SaveAsync(ConvertHistoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        await InitializeAsync();

        if (string.IsNullOrWhiteSpace(item.Title))
            throw new ArgumentException("작업 제목은 필수입니다.", nameof(item));

        if (item.Id == 0)
        {
            item.CreatedAt = DateTime.Now;
            return await _connection!.InsertAsync(item);
        }

        return await _connection!.UpdateAsync(item);
    }

    public async Task<int> DeleteAsync(int id)
    {
        await InitializeAsync();
        return await _connection!.DeleteAsync<ConvertHistoryItem>(id);
    }
}
