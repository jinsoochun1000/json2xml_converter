namespace TikiConverter.Core.Models;

/// <summary>
/// 변환 방향 옵션
/// </summary>
public enum ConvertDirection
{
    Auto,
    JsonToXml,
    XmlToJson
}

/// <summary>
/// 감지된 데이터 포맷
/// </summary>
public enum DetectedFormat
{
    Unknown,
    Json,
    Xml
}
