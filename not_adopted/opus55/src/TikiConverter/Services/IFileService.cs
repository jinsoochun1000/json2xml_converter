namespace TikiConverter.Services;

/// <summary>불러온 텍스트 파일.</summary>
public sealed record PickedTextFile(string FileName, string Content)
{
    public string NameWithoutExtension => Path.GetFileNameWithoutExtension(FileName);
    public string Extension => Path.GetExtension(FileName).ToLowerInvariant();
}

/// <summary>파일 저장 결과. 사용자가 취소한 경우 Cancelled = true.</summary>
public sealed record FileSaveOutcome(bool Success, string? FilePath = null, bool Cancelled = false, string? ErrorMessage = null);

/// <summary>플랫폼 파일 I/O (MAUI FilePicker / CommunityToolkit FileSaver).</summary>
public interface IFileService
{
    /// <summary>.json/.xml/.txt 파일을 선택해 UTF-8 로 읽는다. 취소 시 null.</summary>
    Task<PickedTextFile?> PickTextFileAsync(CancellationToken cancellationToken = default);

    /// <summary>플랫폼 저장 다이얼로그로 텍스트를 UTF-8 로 저장한다.</summary>
    Task<FileSaveOutcome> SaveTextFileAsync(string suggestedFileName, string content, CancellationToken cancellationToken = default);
}

/// <summary>클립보드 접근.</summary>
public interface IClipboardService
{
    Task SetTextAsync(string text);
}
