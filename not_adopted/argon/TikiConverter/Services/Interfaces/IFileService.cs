using TikiConverter.Core.Models;

namespace TikiConverter.Services.Interfaces;

/// <summary>
/// .NET MAUI 네이티브 파일 불러오기 및 저장 서비스 인터페이스
/// </summary>
public interface IFileService
{
    Task<FilePickResult> PickFileAsync();
    Task<(bool Success, string? FilePath, string? ErrorMessage)> SaveFileAsync(string defaultFileName, string content);
}
