namespace tiki_json2xml_converter.Models;

/// <summary>변환 방향.</summary>
public enum ConvertDirection
{
    JsonToXml = 1,
    XmlToJson = 2
}

public static class ConvertDirectionExtensions
{
    /// <summary>"JSON→XML" 형태의 짧은 표시명.</summary>
    public static string ToLabel(this ConvertDirection dir) =>
        dir == ConvertDirection.JsonToXml ? "JSON→XML" : "XML→JSON";

    /// <summary>원문 종류 표시명 (JSON / XML).</summary>
    public static string SourceKind(this ConvertDirection dir) =>
        dir == ConvertDirection.JsonToXml ? "JSON" : "XML";

    /// <summary>결과 종류 표시명 (XML / JSON).</summary>
    public static string ResultKind(this ConvertDirection dir) =>
        dir == ConvertDirection.JsonToXml ? "XML" : "JSON";

    public static ConvertDirection Reverse(this ConvertDirection dir) =>
        dir == ConvertDirection.JsonToXml ? ConvertDirection.XmlToJson : ConvertDirection.JsonToXml;
}
