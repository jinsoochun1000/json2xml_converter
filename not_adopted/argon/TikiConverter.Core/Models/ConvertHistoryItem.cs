using SQLite;

namespace TikiConverter.Core.Models;

/// <summary>
/// SQLite 변환 히스토리 엔티티 (TB_CONVERT_HISTORY)
/// </summary>
[Table("TB_CONVERT_HISTORY")]
public sealed class ConvertHistoryItem
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(200), NotNull]
    public string Title { get; set; } = string.Empty;

    [NotNull]
    public string Direction { get; set; } = string.Empty;

    public string RootElementName { get; set; } = "Root";

    [NotNull]
    public string SourceContent { get; set; } = string.Empty;

    [NotNull]
    public string ResultContent { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
