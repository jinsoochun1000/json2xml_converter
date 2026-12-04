using System.Text;
using CommunityToolkit.Maui.Storage;
using TikiConverter.Core.Models;
using TikiConverter.Services.Interfaces;

namespace TikiConverter.Services;

/// <summary>
/// MAUI FilePicker 및 CommunityToolkit.Maui FileSaver 기반 파일 I/O 서비스
/// </summary>
public sealed class FileService : IFileService
{
    private static readonly FilePickerFileType SupportedFileTypes = new(
        new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            { DevicePlatform.WinUI, new[] { ".json", ".xml", ".txt" } },
            { DevicePlatform.macOS, new[] { "public.json", "public.xml", "public.plain-text" } },
            { DevicePlatform.MacCatalyst, new[] { "public.json", "public.xml", "public.plain-text" } },
            { DevicePlatform.iOS, new[] { "public.json", "public.xml", "public.plain-text" } },
            { DevicePlatform.Android, new[] { "application/json", "text/xml", "application/xml", "text/plain" } }
        });

    public async Task<FilePickResult> PickFileAsync()
    {
        try
        {
            var options = new PickOptions
            {
                PickerTitle = "JSON 또는 XML 파일 선택",
                FileTypes = SupportedFileTypes
            };

            var result = await FilePicker.Default.PickAsync(options);
            if (result is null)
                return FilePickResult.Cancelled();

            await using var stream = await result.OpenReadAsync();
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var content = await reader.ReadToEndAsync();

            return FilePickResult.Ok(result.FileName, content);
        }
        catch (Exception ex)
        {
            return FilePickResult.Fail($"파일을 불러오는 중 오류가 발생했습니다: {ex.Message}");
        }
    }

    public async Task<(bool Success, string? FilePath, string? ErrorMessage)> SaveFileAsync(string defaultFileName, string content)
    {
        try
        {
            var bytes = Encoding.UTF8.GetBytes(content ?? string.Empty);
            await using var stream = new MemoryStream(bytes);

            var saveResult = await FileSaver.Default.SaveAsync(defaultFileName, stream, CancellationToken.None);
            if (saveResult.IsSuccessful)
                return (true, saveResult.FilePath, null);

            if (saveResult.Exception is OperationCanceledException)
                return (false, null, null);

            var error = saveResult.Exception?.Message ?? "파일 저장이 취소되었거나 실패했습니다.";
            return (false, null, error);
        }
        catch (Exception ex)
        {
            return (false, null, $"파일 저장 중 오류가 발생했습니다: {ex.Message}");
        }
    }
}
