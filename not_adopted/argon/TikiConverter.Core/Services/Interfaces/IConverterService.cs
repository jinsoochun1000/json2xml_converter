using TikiConverter.Core.Models;

namespace TikiConverter.Core.Services.Interfaces;

/// <summary>
/// JSON ↔ XML 양방향 변환 및 포맷팅 서비스 인터페이스
/// </summary>
public interface IConverterService
{
    DetectedFormat DetectFormat(string? input);
    ConvertResult Convert(string? input, ConvertOptions options);
    ConvertResult Format(string? input, DetectedFormat formatHint = DetectedFormat.Unknown);
    ConvertResult Minify(string? input, DetectedFormat formatHint = DetectedFormat.Unknown);
    string GetSampleJson();
    string GetSampleXml();
}
