using TikiConverter.Core.Models;

namespace TikiConverter.Core.Services.Interfaces;

/// <summary>
/// SQLite 변환 히스토리 저장소 인터페이스
/// </summary>
public interface IHistoryRepository
{
    Task InitializeAsync();
    Task<List<ConvertHistoryItem>> GetAllAsync(string? searchKeyword = null);
    Task<ConvertHistoryItem?> GetByIdAsync(int id);
    Task<int> SaveAsync(ConvertHistoryItem item);
    Task<int> DeleteAsync(int id);
}
