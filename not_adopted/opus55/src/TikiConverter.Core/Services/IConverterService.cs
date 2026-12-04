using TikiConverter.Core.Models;

namespace TikiConverter.Core.Services;

/// <summary>JSON ↔ XML 변환 및 포맷팅 비즈니스 로직.</summary>
public interface IConverterService
{
    /// <summary>입력 텍스트의 포맷을 추정한다 (첫 비공백 문자 기준).</summary>
    DataFormat DetectFormat(string? input);

    /// <summary>지정한 방향(Auto 면 자동 감지)으로 변환한다. 예외를 던지지 않고 결과로 오류를 돌려준다.</summary>
    ConvertResult Convert(string? input, ConvertDirection direction, ConvertOptions options);

    ConvertResult JsonToXml(string json, ConvertOptions options);

    ConvertResult XmlToJson(string xml, ConvertOptions options);

    /// <summary>JSON/XML 을 들여쓰기 정렬한다.</summary>
    FormatResult Beautify(string? input);

    /// <summary>JSON/XML 의 불필요한 공백을 제거한다.</summary>
    FormatResult Minify(string? input);
}
