using System.Text;
using CommunityToolkit.Maui.Storage;

namespace TikiConverter.Services;

/// <summary>
/// .NET MAUI 네이티브 파일 I/O 구현.
/// 불러오기: <see cref="FilePicker"/> / 저장: CommunityToolkit.Maui <see cref="IFileSaver"/>.
/// </summary>
public sealed class MauiFileService(IFileSaver fileSaver) : IFileService
{
    /// <summary>불러오기 최대 크기 (에디터 응답성을 위해 20MB 로 제한).</summary>
    public const long MaxFileBytes = 20 * 1024 * 1024;

    private static readonly FilePickerFileType DataFileTypes = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        [DevicePlatform.WinUI] = (string[])[".json", ".xml", ".txt"],
        [DevicePlatform.Android] = (string[])["application/json", "application/xml", "text/xml", "text/plain", "application/octet-stream"],
        [DevicePlatform.iOS] = (string[])["public.json", "public.xml", "public.plain-text"],
        [DevicePlatform.MacCatalyst] = (string[])["public.json", "public.xml", "public.plain-text"],
    });

    private static readonly string[] AllowedExtensions = [".json", ".xml", ".txt"];

    public async Task<PickedTextFile?> PickTextFileAsync(CancellationToken cancellationToken = default)
    {
        var picked = await MainThread.InvokeOnMainThreadAsync(() => FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "JSON / XML 파일 선택",
            FileTypes = DataFileTypes,
        }));

        if (picked is null) return null; // 사용자 취소

        var ext = Path.GetExtension(picked.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            throw new InvalidOperationException($"지원하지 않는 파일 형식입니다: {ext} (.json, .xml, .txt 만 가능)");

        await using var stream = await picked.OpenReadAsync();
        if (stream.CanSeek && stream.Length > MaxFileBytes)
            throw new InvalidOperationException($"파일이 너무 큽니다. 최대 {MaxFileBytes / 1024 / 1024}MB 까지 불러올 수 있습니다.");

        // UTF-8 기본, BOM 이 있으면 그 인코딩(UTF-16 등)을 따른다.
        using var reader = new StreamReader(stream, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: true);
        var content = await reader.ReadToEndAsync(cancellationToken);

        return new PickedTextFile(picked.FileName, content);
    }

    public async Task<FileSaveOutcome> SaveTextFileAsync(string suggestedFileName, string content, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream(new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(content));

        var result = await fileSaver.SaveAsync(suggestedFileName, stream, cancellationToken);

        if (result.IsSuccessful)
            return new FileSaveOutcome(true, result.FilePath);

        // 사용자가 다이얼로그를 닫은 경우 CommunityToolkit 은 예외(FileSaveException/OperationCanceled)를 담아 돌려준다.
        var cancelled = result.Exception is OperationCanceledException
                        || result.Exception?.Message.Contains("cancel", StringComparison.OrdinalIgnoreCase) == true;

        return new FileSaveOutcome(false, Cancelled: cancelled, ErrorMessage: result.Exception?.Message);
    }

    /// <summary>파일명으로 쓸 수 없는 문자를 '_' 로 바꾼다.</summary>
    public static string ToSafeFileName(string? title, string extension, string fallback = "converted")
    {
        var name = string.IsNullOrWhiteSpace(title) ? fallback : title.Trim();
        var invalid = Path.GetInvalidFileNameChars().Concat((char[])['<', '>', ':', '"', '/', '\\', '|', '?', '*']).ToHashSet();
        var sb = new StringBuilder(name.Length);
        foreach (var ch in name) sb.Append(invalid.Contains(ch) || char.IsControl(ch) ? '_' : ch);

        var safe = sb.ToString().Trim(' ', '.');
        if (safe.Length == 0) safe = fallback;
        if (safe.Length > 120) safe = safe[..120];
        return safe + extension;
    }
}

public sealed class MauiClipboardService : IClipboardService
{
    public Task SetTextAsync(string text) =>
        MainThread.InvokeOnMainThreadAsync(() => Clipboard.Default.SetTextAsync(text));
}
