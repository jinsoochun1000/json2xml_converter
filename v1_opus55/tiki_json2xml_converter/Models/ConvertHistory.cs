namespace tiki_json2xml_converter.Models;

/// <summary>저장된 변환 작업 1건.</summary>
public class ConvertHistory
{
    public const int TitleMaxLength = 200;
    public const int TagsMaxLength = 200;

    public int Id { get; set; }
    public string Title { get; set; } = "";        // 필수, 200자
    public string? Tags { get; set; }              // 콤마 구분, 200자
    public ConvertDirection Direction { get; set; }
    public string SourceText { get; set; } = "";
    public string ResultText { get; set; } = "";
    public string OptionsJson { get; set; } = "{}";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>태그 문자열을 콤마로 나눈 목록 (공백 제거, 빈 항목 제외).</summary>
    public IEnumerable<string> TagList =>
        (Tags ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
