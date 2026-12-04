using SQLite;
using TikiConverter.Core.Models;

namespace TikiConverter.Core.Data;

/// <summary>
/// sqlite-net-pcl 기반 변환 내역 저장소. 첫 사용 시 DB 파일과 TB_CONVERT_HISTORY 테이블을 생성한다.
/// </summary>
public sealed class SqliteHistoryRepository : IHistoryRepository, IAsyncDisposable
{
    private const SQLiteOpenFlags Flags =
        SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache;

    private readonly string _databasePath;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;

    public SqliteHistoryRepository(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        _databasePath = databasePath;
    }

    public string DatabasePath => _databasePath;

    private async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        if (_connection is not null) return _connection;

        await _initLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_connection is null)
            {
                var dir = Path.GetDirectoryName(_databasePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                // DateTime 을 ticks 로 저장 (storeDateTimeAsTicks: true)
                var conn = new SQLiteAsyncConnection(_databasePath, Flags, storeDateTimeAsTicks: true);
                await conn.CreateTableAsync<ConvertHistory>().ConfigureAwait(false);
                _connection = conn;
            }
            return _connection;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task<IReadOnlyList<ConvertHistory>> GetAllAsync(string? keyword = null, int limit = 500)
    {
        var db = await GetConnectionAsync().ConfigureAwait(false);
        var query = db.Table<ConvertHistory>();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim();
            query = query.Where(h => h.Title.Contains(k));
        }

        return await query.OrderByDescending(h => h.UpdatedAt).Take(limit).ToListAsync().ConfigureAwait(false);
    }

    public async Task<ConvertHistory?> GetAsync(int id)
    {
        var db = await GetConnectionAsync().ConfigureAwait(false);
        return await db.FindAsync<ConvertHistory>(id).ConfigureAwait(false);
    }

    public async Task<int> SaveAsync(ConvertHistory item)
    {
        ArgumentNullException.ThrowIfNull(item);

        item.Title = (item.Title ?? string.Empty).Trim();
        if (item.Title.Length == 0)
            throw new ArgumentException("작업 제목은 필수입니다.", nameof(item));
        if (item.Title.Length > ConvertHistory.TitleMaxLength)
            throw new ArgumentException($"작업 제목은 최대 {ConvertHistory.TitleMaxLength}자입니다.", nameof(item));

        var db = await GetConnectionAsync().ConfigureAwait(false);
        var now = DateTime.UtcNow;
        item.UpdatedAt = now;

        if (item.Id != 0 && await db.FindAsync<ConvertHistory>(item.Id).ConfigureAwait(false) is { } existing)
        {
            item.CreatedAt = existing.CreatedAt;
            await db.UpdateAsync(item).ConfigureAwait(false);
        }
        else
        {
            item.Id = 0;
            item.CreatedAt = now;
            await db.InsertAsync(item).ConfigureAwait(false);
        }
        return item.Id;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var db = await GetConnectionAsync().ConfigureAwait(false);
        return await db.DeleteAsync<ConvertHistory>(id).ConfigureAwait(false) > 0;
    }

    public async Task<int> CountAsync()
    {
        var db = await GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ConvertHistory>().CountAsync().ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.CloseAsync().ConfigureAwait(false);
            _connection = null;
        }
        _initLock.Dispose();
    }
}
