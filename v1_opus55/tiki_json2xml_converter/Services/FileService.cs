using System.Text;
using CommunityToolkit.Maui.Storage;

namespace tiki_json2xml_converter.Services;

public interface IFileService
{
    /// <summary>
    /// 파일을 골라 내용을 읽는다. 취소하면 null.
    /// <paramref name="confirmLargeFile"/> 는 10MB 초과 파일일 때 (파일명, 크기)로 호출되며 false 면 읽지 않고 null 을 돌려준다.
    /// </summary>
    Task<(string FileName, string Content)?> OpenAsync(Func<string, long, Task<bool>>? confirmLargeFile = null);

    /// <summary>저장 위치를 골라 UTF-8(BOM 없음)으로 저장한다. 저장 경로를 돌려주고, 취소면 null.</summary>
    Task<string?> SaveAsync(string suggestedName, string content);
}

public class FileService(IFileSaver fileSaver) : IFileService
{
    private static readonly FilePickerFileType SupportedTypes = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        [DevicePlatform.WinUI] = new[] { ".json", ".xml", ".txt" },
        [DevicePlatform.Android] = new[] { "application/json", "application/xml", "text/xml", "text/plain" },
        [DevicePlatform.iOS] = new[] { "public.json", "public.xml", "public.plain-text" },
        [DevicePlatform.MacCatalyst] = new[] { "public.json", "public.xml", "public.plain-text" },
    });

    public async Task<(string FileName, string Content)?> OpenAsync(Func<string, long, Task<bool>>? confirmLargeFile = null)
    {
        var picked = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "JSON / XML / TXT 파일 선택",
            FileTypes = SupportedTypes,
        });
        if (picked is null) return null;

        await using var stream = await picked.OpenReadAsync();
        long? length = stream.CanSeek ? stream.Length : null;
        if (length is null && File.Exists(picked.FullPath))
            length = new FileInfo(picked.FullPath).Length;

        if (length > FileHelpers.LargeFileThreshold && confirmLargeFile is not null
            && !await confirmLargeFile(picked.FileName, length.Value))
            return null;

        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        var bytes = ms.ToArray();
        var (text, _) = await Task.Run(() => FileHelpers.DecodeText(bytes));
        return (picked.FileName, text);
    }

    public async Task<string?> SaveAsync(string suggestedName, string content)
    {
        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(content);
        using var ms = new MemoryStream(bytes);
        var result = await fileSaver.SaveAsync(suggestedName, ms, CancellationToken.None);
        if (result.IsSuccessful) return result.FilePath;

        // 사용자가 취소한 경우 CommunityToolkit 은 "Operation cancelled" 예외를 결과에 담아 돌려준다.
        if (result.Exception is null or OperationCanceledException
            || result.Exception.Message.Contains("cancel", StringComparison.OrdinalIgnoreCase))
            return null;
        throw result.Exception;
    }
}
