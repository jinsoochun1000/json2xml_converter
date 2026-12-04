namespace TikiConverter.Core.Models;

/// <summary>데이터 포맷.</summary>
public enum DataFormat
{
    Unknown = 0,
    Json = 1,
    Xml = 2,
}

/// <summary>변환 방향. Auto 는 입력 내용으로 방향을 결정한다.</summary>
public enum ConvertDirection
{
    Auto = 0,
    JsonToXml = 1,
    XmlToJson = 2,
}

/// <summary>변환 옵션.</summary>
public sealed record ConvertOptions
{
    public const string DefaultRootName = "Root";
    public const string DefaultArrayItemName = "Item";

    /// <summary>JSON → XML 변환 시 감싸는 루트 엘리먼트 이름.</summary>
    public string RootName { get; init; } = DefaultRootName;

    /// <summary>들여쓰기(Pretty Print) 여부.</summary>
    public bool Indent { get; init; } = true;

    /// <summary>
    /// JSON → XML: 단일 루트 객체여도 항상 RootName 으로 감싼다.
    /// false 이면 <c>{"order": {...}}</c> 처럼 루트가 하나뿐인 JSON 은 그 키를 루트로 사용한다.
    /// </summary>
    public bool AlwaysWrapRoot { get; init; }

    /// <summary>XML → JSON: 최상위 루트 엘리먼트를 결과 JSON 에서 생략한다.</summary>
    public bool OmitRootOnXmlToJson { get; init; }

    /// <summary>JSON → XML 결과에 XML 선언(&lt;?xml ...?&gt;)을 포함한다.</summary>
    public bool IncludeXmlDeclaration { get; init; } = true;
}

/// <summary>파싱/변환 오류 정보. Line/Column 은 1부터 시작하며 알 수 없으면 null.</summary>
public sealed record ConvertError(string Message, int? Line = null, int? Column = null)
{
    public string Location => Line is null ? string.Empty
        : Column is null ? $"Line {Line}" : $"Line {Line}, Column {Column}";
}

/// <summary>변환 결과.</summary>
public sealed record ConvertResult
{
    public bool Success { get; private init; }
    public string Output { get; private init; } = string.Empty;
    public DataFormat SourceFormat { get; private init; }
    public DataFormat TargetFormat { get; private init; }
    public ConvertDirection Direction { get; private init; }
    public ConvertError? Error { get; private init; }

    public static ConvertResult Ok(string output, ConvertDirection direction) => new()
    {
        Success = true,
        Output = output,
        Direction = direction,
        SourceFormat = direction == ConvertDirection.JsonToXml ? DataFormat.Json : DataFormat.Xml,
        TargetFormat = direction == ConvertDirection.JsonToXml ? DataFormat.Xml : DataFormat.Json,
    };

    public static ConvertResult Fail(ConvertError error, ConvertDirection direction = ConvertDirection.Auto) => new()
    {
        Success = false,
        Error = error,
        Direction = direction,
    };
}

/// <summary>포맷팅/압축 결과.</summary>
public sealed record FormatResult(bool Success, string Output, DataFormat Format, ConvertError? Error = null);

public static class ConvertDirectionExtensions
{
    public static string ToDisplay(this ConvertDirection d) => d switch
    {
        ConvertDirection.JsonToXml => "JSON → XML",
        ConvertDirection.XmlToJson => "XML → JSON",
        _ => "자동 감지",
    };

    public static string ToDisplay(this DataFormat f) => f switch
    {
        DataFormat.Json => "JSON",
        DataFormat.Xml => "XML",
        _ => "알 수 없음",
    };

    public static string FileExtension(this DataFormat f) => f switch
    {
        DataFormat.Json => ".json",
        DataFormat.Xml => ".xml",
        _ => ".txt",
    };
}
