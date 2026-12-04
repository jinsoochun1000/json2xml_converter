using System.Text;
using tiki_json2xml_converter.Models;

namespace tiki_json2xml_converter.Services;

/// <summary>파일 입출력에 쓰는 순수 함수 모음 (MAUI 의존성 없음 → 단위 테스트 가능).</summary>
public static class FileHelpers
{
    public const long LargeFileThreshold = 10L * 1024 * 1024; // 10MB

    private static readonly char[] InvalidFileNameChars =
        ['<', '>', ':', '"', '/', '\\', '|', '?', '*'];

    /// <summary>
    /// 바이트 배열의 인코딩을 판별해 문자열로 디코딩한다.
    /// BOM(UTF-8 / UTF-16 LE·BE) 우선, BOM 이 없으면 UTF-16 패턴 → 엄격한 UTF-8 → CP949(EUC-KR) 순으로 시도한다.
    /// </summary>
    public static (string Text, string EncodingName) DecodeText(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return (new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3), "UTF-8 (BOM)");
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return (Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2), "UTF-16 LE");
        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            return (Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2), "UTF-16 BE");

        // BOM 없는 UTF-16: ASCII 위주 텍스트면 짝수/홀수 바이트에 0 이 많다.
        if (bytes.Length >= 4 && bytes.Length % 2 == 0)
        {
            int sample = Math.Min(bytes.Length, 4096), evenZero = 0, oddZero = 0;
            for (var i = 0; i < sample; i++)
                if (bytes[i] == 0) { if (i % 2 == 0) evenZero++; else oddZero++; }
            var half = sample / 2;
            if (oddZero > half * 0.4 && evenZero < half * 0.05)
                return (Encoding.Unicode.GetString(bytes), "UTF-16 LE");
            if (evenZero > half * 0.4 && oddZero < half * 0.05)
                return (Encoding.BigEndianUnicode.GetString(bytes), "UTF-16 BE");
        }

        try
        {
            var strict = new UTF8Encoding(false, throwOnInvalidBytes: true);
            return (strict.GetString(bytes), "UTF-8");
        }
        catch (DecoderFallbackException)
        {
            try
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                return (Encoding.GetEncoding(949).GetString(bytes), "CP949");
            }
            catch (Exception)
            {
                return (Encoding.UTF8.GetString(bytes), "UTF-8 (손상된 문자 대체)");
            }
        }
    }

    /// <summary>
    /// 파일 확장자/내용으로 변환 방향을 판별한다.
    /// .json → JSON→XML, .xml → XML→JSON, 그 외(.txt)는 첫 글자({, [ → JSON / &lt; → XML). 판별 불가면 null.
    /// </summary>
    public static ConvertDirection? DetectDirection(string fileName, string content)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (ext == ".json") return ConvertDirection.JsonToXml;
        if (ext == ".xml") return ConvertDirection.XmlToJson;
        return DetectByContent(content);
    }

    /// <summary>
    /// 원문 내용의 첫 글자(공백·BOM 제외)로 JSON/XML 을 판별한다 ({, [ → JSON / &lt; → XML). 판별 불가면 null.
    /// 앞부분만 보므로 큰 원문에서도 비용이 거의 없다.
    /// </summary>
    public static ConvertDirection? DetectByContent(string content)
    {
        foreach (var c in content)
        {
            if (char.IsWhiteSpace(c) || c == '﻿') continue;
            return c switch
            {
                '{' or '[' => ConvertDirection.JsonToXml,
                '<' => ConvertDirection.XmlToJson,
                _ => null,
            };
        }
        return null;
    }

    /// <summary>파일명에 쓸 수 없는 문자(Windows 기준)와 제어 문자를 '_' 로 치환한다.</summary>
    public static string SanitizeFileName(string name)
    {
        var sb = new StringBuilder(name.Length);
        foreach (var c in name.Trim())
            sb.Append(char.IsControl(c) || Array.IndexOf(InvalidFileNameChars, c) >= 0 ? '_' : c);
        var result = sb.ToString().TrimEnd('.', ' ');
        return result.Length == 0 ? "converted" : result;
    }

    /// <summary>"{제목 또는 converted}_yyyyMMdd_HHmmss.{ext}" 형식의 기본 파일명.</summary>
    public static string BuildExportFileName(string? title, string extension, DateTime now)
    {
        var baseName = string.IsNullOrWhiteSpace(title) ? "converted" : title.Trim();
        if (baseName.Length > 100) baseName = baseName[..100];
        return $"{SanitizeFileName(baseName)}_{now:yyyyMMdd_HHmmss}.{extension.TrimStart('.')}";
    }
}
