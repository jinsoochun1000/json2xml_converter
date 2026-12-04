using SQLite;

namespace TikiConverter.Core.Models;

/// <summary>변환 내역 (TB_CONVERT_HISTORY).</summary>
[Table("TB_CONVERT_HISTORY")]
public sealed class ConvertHistory
{
    public const int TitleMaxLength = 200;

    [PrimaryKey, AutoIncrement, Column("ID")]
    public int Id { get; set; }

    [Column("TITLE"), MaxLength(TitleMaxLength), NotNull, Indexed]
    public string Title { get; set; } = string.Empty;

    /// <summary>실제 수행된 변환 방향 (JsonToXml / XmlToJson).</summary>
    [Column("DIRECTION"), NotNull]
    public ConvertDirection Direction { get; set; }

    [Column("ROOT_NAME"), MaxLength(100)]
    public string RootName { get; set; } = ConvertOptions.DefaultRootName;

    [Column("SOURCE_TEXT"), NotNull]
    public string SourceText { get; set; } = string.Empty;

    [Column("RESULT_TEXT"), NotNull]
    public string ResultText { get; set; } = string.Empty;

    /// <summary>UTC 기준 생성 일시.</summary>
    [Column("CREATED_AT"), Indexed]
    public DateTime CreatedAt { get; set; }

    /// <summary>UTC 기준 수정 일시.</summary>
    [Column("UPDATED_AT")]
    public DateTime UpdatedAt { get; set; }

    [Ignore]
    public DataFormat ResultFormat => Direction == ConvertDirection.XmlToJson ? DataFormat.Json : DataFormat.Xml;
}
