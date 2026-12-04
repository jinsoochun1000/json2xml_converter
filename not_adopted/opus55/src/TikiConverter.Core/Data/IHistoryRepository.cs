using TikiConverter.Core.Models;

namespace TikiConverter.Core.Data;

/// <summary>변환 내역 영속성 (로컬 SQLite).</summary>
public interface IHistoryRepository
{
    /// <summary>최신순 목록. keyword 가 있으면 제목 LIKE 검색.</summary>
    Task<IReadOnlyList<ConvertHistory>> GetAllAsync(string? keyword = null, int limit = 500);

    Task<ConvertHistory?> GetAsync(int id);

    /// <summary>Id 가 0 이면 INSERT, 아니면 UPDATE. 저장된 Id 를 반환한다.</summary>
    Task<int> SaveAsync(ConvertHistory item);

    Task<bool> DeleteAsync(int id);

    Task<int> CountAsync();
}
