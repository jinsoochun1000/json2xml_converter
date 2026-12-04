namespace TikiConverter.Core.Models;

/// <summary>
/// 로컬 파일 불러오기 결과 모델
/// </summary>
public sealed class FilePickResult
{
    public bool Success { get; init; }
    public bool IsCancelled { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string FileNameWithoutExtension { get; init; } = string.Empty;
    public string Extension { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public string? ErrorMessage { get; init; }

    public static FilePickResult Cancelled() => new() { IsCancelled = true };

    public static FilePickResult Fail(string errorMessage) => new() { ErrorMessage = errorMessage };

    public static FilePickResult Ok(string fileName, string content) => new()
    {
        Success = true,
        FileName = fileName,
        FileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName),
        Extension = Path.GetExtension(fileName).ToLowerInvariant(),
        Content = content
    };
}
