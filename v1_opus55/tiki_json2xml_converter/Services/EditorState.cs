using tiki_json2xml_converter.Models;

namespace tiki_json2xml_converter.Services;

public enum EditorStatus { Normal, Error, Changed }

/// <summary>변환 화면 → 하단 상태바로 전달되는 상태.</summary>
public class EditorState
{
    /// <summary>변환 화면이 열려 있지 않으면 null.</summary>
    public ConvertDirection? Mode { get; private set; }
    public int SourceLength { get; private set; }
    public int SourceLines { get; private set; }
    public int ResultLength { get; private set; }
    public long? ElapsedMs { get; private set; }
    public EditorStatus Status { get; private set; } = EditorStatus.Normal;
    public string? ListSummary { get; private set; }

    public event Action? Changed;

    public void Update(ConvertDirection mode, string source, string result, EditorStatus status, long? elapsedMs)
    {
        Mode = mode;
        SourceLength = source.Length;
        SourceLines = CountLines(source);
        ResultLength = result.Length;
        Status = status;
        ElapsedMs = elapsedMs;
        ListSummary = null;
        Changed?.Invoke();
    }

    /// <summary>목록 화면용 상태.</summary>
    public void SetList(string summary)
    {
        Mode = null;
        ListSummary = summary;
        Status = EditorStatus.Normal;
        ElapsedMs = null;
        Changed?.Invoke();
    }

    public static int CountLines(string text)
    {
        if (text.Length == 0) return 0;
        var lines = 1;
        foreach (var c in text.AsSpan())
            if (c == '\n') lines++;
        return lines;
    }
}
