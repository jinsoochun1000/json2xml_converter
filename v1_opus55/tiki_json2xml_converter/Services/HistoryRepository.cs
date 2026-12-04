using tiki_json2xml_converter.Data;
using tiki_json2xml_converter.Models;
using Microsoft.EntityFrameworkCore;

namespace tiki_json2xml_converter.Services;

public interface IHistoryRepository
{
    /// <summary>제목·태그 검색 + 방향 필터. 목록용이라 SourceText/ResultText 는 비워서 돌려준다.</summary>
    Task<List<ConvertHistory>> SearchAsync(string? keyword, ConvertDirection? dir);
    Task<ConvertHistory?> GetAsync(int id);
    /// <summary>Id 가 0 이거나 없는 레코드면 Insert, 있으면 Update. 저장된 Id 를 돌려준다.</summary>
    Task<int> UpsertAsync(ConvertHistory item);
    Task DeleteAsync(int id);
}

/// <summary>호출마다 DbContext 를 새로 만드는 저장소 (Singleton 으로 등록해도 안전).</summary>
public class HistoryRepository(IDbContextFactory<AppDbContext> factory) : IHistoryRepository
{
    public async Task<List<ConvertHistory>> SearchAsync(string? keyword, ConvertDirection? dir)
    {
        await using var db = await factory.CreateDbContextAsync();
        var q = db.Histories.AsNoTracking();

        if (dir is { } d)
            q = q.Where(x => x.Direction == d);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            // LIKE 와일드카드 문자는 이스케이프해서 문자 그대로 검색
            var k = keyword.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            q = q.Where(x => EF.Functions.Like(x.Title, "%" + k + "%", "\\")
                          || (x.Tags != null && EF.Functions.Like(x.Tags, "%" + k + "%", "\\")));
        }

        return await q
            .OrderByDescending(x => x.UpdatedAt)
            .Select(x => new ConvertHistory
            {
                Id = x.Id,
                Title = x.Title,
                Tags = x.Tags,
                Direction = x.Direction,
                OptionsJson = x.OptionsJson,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
            })
            .ToListAsync();
    }

    public async Task<ConvertHistory?> GetAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Histories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<int> UpsertAsync(ConvertHistory item)
    {
        await using var db = await factory.CreateDbContextAsync();
        var now = DateTime.Now;

        var existing = item.Id > 0 ? await db.Histories.FirstOrDefaultAsync(x => x.Id == item.Id) : null;
        if (existing is null)
        {
            var entity = new ConvertHistory
            {
                Title = item.Title,
                Tags = item.Tags,
                Direction = item.Direction,
                SourceText = item.SourceText,
                ResultText = item.ResultText,
                OptionsJson = item.OptionsJson,
                CreatedAt = now,
                UpdatedAt = now,
            };
            db.Histories.Add(entity);
            await db.SaveChangesAsync();
            return entity.Id;
        }

        existing.Title = item.Title;
        existing.Tags = item.Tags;
        existing.Direction = item.Direction;
        existing.SourceText = item.SourceText;
        existing.ResultText = item.ResultText;
        existing.OptionsJson = item.OptionsJson;
        existing.UpdatedAt = now;
        await db.SaveChangesAsync();
        return existing.Id;
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Histories.Where(x => x.Id == id).ExecuteDeleteAsync();
    }
}
