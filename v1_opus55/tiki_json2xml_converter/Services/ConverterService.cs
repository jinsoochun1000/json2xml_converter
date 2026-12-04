using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using tiki_json2xml_converter.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using Formatting = Newtonsoft.Json.Formatting;

namespace tiki_json2xml_converter.Services;

/// <summary>
/// JSON ↔ XML 변환 엔진. Newtonsoft.Json 의 XmlNodeConverter 를 기반으로 하며
/// 모든 예외를 <see cref="ConvertResult"/> 로 바꿔 돌려준다 (MAUI 의존성 없음 → 단위 테스트에서 직접 사용).
/// XML 이름 규칙에 어긋나는 키/루트명(숫자로 시작, 공백 포함 등)은 XmlNodeConverter 가 내부에서
/// XmlConvert.EncodeName 으로 인코딩한다 (예: "1st" → "_x0031_st"). 여기서 한 번 더 인코딩하면 이중 인코딩되므로 하지 않는다.
/// </summary>
public partial class ConverterService : IConverterService
{
    public const string XmlDeclaration = "<?xml version=\"1.0\" encoding=\"utf-8\"?>";
    private const int MaxJsonDepth = 256;
    private const string NewLine = "\n";

    // ------------------------------------------------------------------ Convert

    public ConvertResult Convert(string source, ConvertDirection dir, ConvertOptions opt)
    {
        var sw = Stopwatch.StartNew();
        if (string.IsNullOrWhiteSpace(source))
            return ConvertResult.Fail("원문을 입력하세요.", null, null, sw.ElapsedMilliseconds);

        opt = (opt ?? new ConvertOptions()).Clone().Normalize();
        try
        {
            var output = dir == ConvertDirection.JsonToXml
                ? JsonToXml(source, opt)
                : XmlToJson(source, opt);
            return ConvertResult.Ok(output, sw.ElapsedMilliseconds);
        }
        catch (SourceFormatException ex)
        {
            return ConvertResult.Fail(ex.Message, ex.Line, ex.Column, sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            var (line, col) = ExtractLineInfo(ex);
            return ConvertResult.Fail(DescribeConversionError(ex), line, col, sw.ElapsedMilliseconds);
        }
    }

    // ------------------------------------------------------------------ JSON → XML

    private static string JsonToXml(string source, ConvertOptions opt)
    {
        var token = ParseJson(source);

        string? rootName;
        JToken body;

        // "?xml" 선언 속성은 옵션으로 직접 쓰므로 제거한다.
        if (token is JObject obj && obj.Property("?xml") is { } decl)
            decl.Remove();

        switch (token)
        {
            case JObject o when o.Count == 1 && IsElementProperty(o.Properties().First()):
                // 단일 속성 객체: 그 속성명을 루트로 사용
                rootName = null;
                body = o;
                break;
            case JObject o:
                rootName = opt.RootElementName;
                body = o;
                break;
            case JArray arr:
                // 최상위 배열: { "item": [...] } 로 감싼 뒤 루트로 감싼다
                rootName = opt.RootElementName;
                body = new JObject { ["item"] = arr };
                break;
            default:
                // 단일 값: <root>값</root>
                rootName = opt.RootElementName;
                body = new JObject { ["#text"] = token };
                break;
        }

        var converter = new XmlNodeConverter
        {
            DeserializeRootElementName = rootName,
            WriteArrayAttribute = opt.WriteArrayAttribute,
        };
        var serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            DateParseHandling = DateParseHandling.None,
            FloatParseHandling = FloatParseHandling.Decimal,
            MaxDepth = MaxJsonDepth,
            Converters = { converter },
        });

        XmlDocument? doc;
        using (var reader = body.CreateReader())
            doc = serializer.Deserialize<XmlDocument>(reader);
        if (doc?.DocumentElement is null)
            throw new InvalidOperationException("XML 루트 요소를 만들 수 없습니다.");

        foreach (var d in doc.ChildNodes.OfType<XmlDeclaration>().ToList())
            doc.RemoveChild(d);

        return WriteXml(doc, opt.IncludeXmlDeclaration ? XmlDeclaration : null, opt.XmlIndentSize);
    }

    /// <summary>루트 요소로 쓸 수 있는 속성인지 (속성/텍스트/메타데이터가 아니고 값이 배열이 아님).</summary>
    private static bool IsElementProperty(JProperty p) =>
        p.Value.Type != JTokenType.Array
        && p.Name.Length > 0
        && p.Name[0] is not ('@' or '#' or '$' or '?');

    private static string WriteXml(XmlDocument doc, string? declaration, int indentSize)
    {
        var settings = new XmlWriterSettings
        {
            OmitXmlDeclaration = true,
            Indent = indentSize > 0,
            IndentChars = new string(' ', Math.Max(indentSize, 0)),
            NewLineChars = NewLine,
            NewLineHandling = NewLineHandling.Replace,
            Encoding = new UTF8Encoding(false),
        };
        var sb = new StringBuilder();
        if (declaration is not null)
        {
            sb.Append(declaration);
            sb.Append(NewLine);
        }
        using (var sw = new StringWriter(sb, CultureInfo.InvariantCulture))
        using (var xw = XmlWriter.Create(sw, settings))
            doc.Save(xw);
        return sb.ToString();
    }

    // ------------------------------------------------------------------ XML → JSON

    private static string XmlToJson(string source, ConvertOptions opt)
    {
        var doc = LoadXmlDocument(source);

        foreach (var d in doc.ChildNodes.OfType<XmlDeclaration>().ToList())
            doc.RemoveChild(d);

        var formatting = opt.JsonIndent ? Formatting.Indented : Formatting.None;
        var json = JsonConvert.SerializeXmlNode(doc, opt.InferValueTypes ? Formatting.None : formatting, opt.OmitRootObject);

        if (opt.InferValueTypes)
        {
            using var reader = new JsonTextReader(new StringReader(json))
            {
                DateParseHandling = DateParseHandling.None,
                FloatParseHandling = FloatParseHandling.Decimal,
                MaxDepth = MaxJsonDepth,
            };
            var token = JToken.ReadFrom(reader);
            token = InferValueTypes(token);
            json = token.ToString(formatting);
        }

        return NormalizeNewLines(json);
    }

    /// <summary>XXE 방지 설정으로 XML 을 읽는다 (DTD 금지, 외부 리졸버 없음).</summary>
    private static XmlDocument LoadXmlDocument(string source)
    {
        var settings = CreateSecureReaderSettings();
        var doc = new XmlDocument { XmlResolver = null, PreserveWhitespace = false };
        try
        {
            using var sr = new StringReader(source);
            using var xr = XmlReader.Create(sr, settings);
            doc.Load(xr);
        }
        catch (XmlException ex)
        {
            throw ToSourceFormatException(ex);
        }
        return doc;
    }

    private static XmlReaderSettings CreateSecureReaderSettings() => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreWhitespace = true,
        MaxCharactersFromEntities = 1024,
    };

    private static SourceFormatException ToSourceFormatException(XmlException ex)
    {
        var line = ex.LineNumber > 0 ? ex.LineNumber : (int?)null;
        var col = ex.LinePosition > 0 ? ex.LinePosition : (int?)null;
        var msg = ex.Message.Contains("DTD", StringComparison.OrdinalIgnoreCase)
            ? "보안상 DTD(<!DOCTYPE>)가 포함된 XML은 처리할 수 없습니다."
            : "XML 파싱 오류: " + StripPositionSuffix(ex.Message);
        return new SourceFormatException(msg, line, col, ex);
    }

    [GeneratedRegex(@"^-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex NumberRegex();

    /// <summary>
    /// 문자열 값의 타입을 추론한다. "true"/"false" → bool, 숫자 문자열 → number.
    /// 앞자리 0("007")이나 유효숫자 15자리 초과 값은 문자열로 유지한다.
    /// </summary>
    public static JToken InferValueTypes(JToken token)
    {
        switch (token)
        {
            case JObject o:
                foreach (var p in o.Properties().ToList())
                    p.Value = InferValueTypes(p.Value);
                return o;
            case JArray a:
                for (var i = 0; i < a.Count; i++)
                    a[i] = InferValueTypes(a[i]);
                return a;
            case JValue { Type: JTokenType.String } v:
                return InferScalar((string)v.Value!) ?? v;
            default:
                return token;
        }
    }

    private static JValue? InferScalar(string s)
    {
        if (s == "true") return new JValue(true);
        if (s == "false") return new JValue(false);
        if (s.Length == 0 || !NumberRegex().IsMatch(s)) return null;

        var mantissaEnd = s.IndexOfAny(['e', 'E']);
        var mantissa = mantissaEnd < 0 ? s : s[..mantissaEnd];
        var digitCount = mantissa.Count(char.IsAsciiDigit);
        if (digitCount > 15) return null;

        if (mantissaEnd < 0 && !s.Contains('.'))
            return long.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var l) ? new JValue(l) : null;
        if (mantissaEnd < 0)
            return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var m) ? new JValue(m) : null;
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && double.IsFinite(d)
            ? new JValue(d) : null;
    }

    // ------------------------------------------------------------------ Pretty / Minify

    public string Pretty(string text, ConvertDirection dir) => Format(text, dir, pretty: true);

    public string Minify(string text, ConvertDirection dir) => Format(text, dir, pretty: false);

    private static string Format(string text, ConvertDirection dir, bool pretty)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new SourceFormatException("원문을 입력하세요.", null, null);

        if (dir == ConvertDirection.JsonToXml)
        {
            var token = ParseJson(text);
            return NormalizeNewLines(token.ToString(pretty ? Formatting.Indented : Formatting.None));
        }

        XDocument xdoc;
        try
        {
            using var sr = new StringReader(text);
            var settings = CreateSecureReaderSettings();
            settings.IgnoreWhitespace = true;
            using var xr = XmlReader.Create(sr, settings);
            xdoc = XDocument.Load(xr, LoadOptions.None);
        }
        catch (XmlException ex)
        {
            throw ToSourceFormatException(ex);
        }

        var ws = new XmlWriterSettings
        {
            OmitXmlDeclaration = true,
            Indent = pretty,
            IndentChars = "  ",
            NewLineChars = NewLine,
            NewLineHandling = NewLineHandling.Replace,
        };
        var sb = new StringBuilder();
        if (xdoc.Declaration is not null)
        {
            sb.Append(xdoc.Declaration);
            if (pretty) sb.Append(NewLine);
        }
        using (var sw = new StringWriter(sb, CultureInfo.InvariantCulture))
        using (var xw = XmlWriter.Create(sw, ws))
            xdoc.Save(xw);
        return sb.ToString();
    }

    // ------------------------------------------------------------------ JSON parse helpers

    /// <summary>
    /// JSON 을 엄격하게 파싱한다. Newtonsoft 로 파싱한 뒤(JsonReaderException 줄/열),
    /// Newtonsoft 가 허용하는 비표준 문법(후행 콤마, 주석, 작은따옴표 등)은 System.Text.Json 으로 한 번 더 검사한다.
    /// </summary>
    internal static JToken ParseJson(string text)
    {
        JToken token;
        try
        {
            using var reader = new JsonTextReader(new StringReader(text))
            {
                DateParseHandling = DateParseHandling.None,
                FloatParseHandling = FloatParseHandling.Decimal,
                MaxDepth = MaxJsonDepth,
            };
            token = JToken.ReadFrom(reader, new JsonLoadSettings
            {
                CommentHandling = CommentHandling.Ignore,
                DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Replace,
            });
            // 뒤에 남은 내용이 있으면 오류
            while (reader.Read())
            {
                if (reader.TokenType != JsonToken.Comment)
                    throw new JsonReaderException(
                        "JSON 값 뒤에 추가 내용이 있습니다.", reader.Path, reader.LineNumber, reader.LinePosition, null);
            }
        }
        catch (JsonReaderException ex)
        {
            throw new SourceFormatException(
                "JSON 파싱 오류: " + StripPositionSuffix(ex.Message),
                ex.LineNumber > 0 ? ex.LineNumber : null,
                ex.LinePosition > 0 ? ex.LinePosition : null, ex);
        }

        ValidateStrictJson(text);
        return token;
    }

    private static void ValidateStrictJson(string text)
    {
        try
        {
            using var _ = System.Text.Json.JsonDocument.Parse(text, new System.Text.Json.JsonDocumentOptions
            {
                AllowTrailingCommas = false,
                CommentHandling = System.Text.Json.JsonCommentHandling.Disallow,
                MaxDepth = MaxJsonDepth,
            });
        }
        catch (System.Text.Json.JsonException ex)
        {
            int? line = ex.LineNumber is { } ln ? (int)ln + 1 : null;
            int? col = null;
            if (ex.LineNumber is { } l0 && ex.BytePositionInLine is { } bytePos)
                col = ByteOffsetToColumn(text, (int)l0, (int)bytePos);
            throw new SourceFormatException("JSON 파싱 오류: " + DescribeStrictJsonError(ex.Message), line, col, ex);
        }
    }

    private static string DescribeStrictJsonError(string message)
    {
        if (message.Contains("trailing comma", StringComparison.OrdinalIgnoreCase))
            return "마지막 항목 뒤에 콤마(,)가 있습니다. (후행 콤마는 표준 JSON 에서 허용되지 않습니다)";
        if (message.Contains("comment", StringComparison.OrdinalIgnoreCase))
            return "주석은 표준 JSON 에서 허용되지 않습니다.";
        return StripPositionSuffix(message);
    }

    /// <summary>0 기반 줄 번호 + 줄 내 UTF-8 바이트 위치를 1 기반 문자 열 번호로 바꾼다.</summary>
    private static int ByteOffsetToColumn(string text, int zeroBasedLine, int bytePos)
    {
        var lineStart = 0;
        for (var i = 0; i < zeroBasedLine; i++)
        {
            var next = text.IndexOf('\n', lineStart);
            if (next < 0) break;
            lineStart = next + 1;
        }
        var lineEnd = text.IndexOf('\n', lineStart);
        var line = lineEnd < 0 ? text[lineStart..] : text[lineStart..lineEnd];
        var bytes = Encoding.UTF8.GetBytes(line);
        bytePos = Math.Clamp(bytePos, 0, bytes.Length);
        return Encoding.UTF8.GetCharCount(bytes, 0, bytePos) + 1;
    }

    // ------------------------------------------------------------------ misc helpers

    [GeneratedRegex(@"\s*(Path '[^']*', )?line \d+, position \d+\.?\s*$|\s*LineNumber: \d+ \| BytePositionInLine: \d+\.?\s*$|\s*Line \d+, position \d+\.?\s*$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex PositionSuffixRegex();

    /// <summary>예외 메시지 끝의 "line 1, position 5." 같은 위치 정보를 제거한다 (별도로 표시하므로).</summary>
    private static string StripPositionSuffix(string message)
    {
        var stripped = PositionSuffixRegex().Replace(message, "").Trim();
        return stripped.Length == 0 ? message : stripped;
    }

    private static (int? Line, int? Column) ExtractLineInfo(Exception ex) => ex switch
    {
        JsonReaderException j when j.LineNumber > 0 => (j.LineNumber, j.LinePosition > 0 ? j.LinePosition : null),
        JsonSerializationException j when j.LineNumber > 0 => (j.LineNumber, j.LinePosition > 0 ? j.LinePosition : null),
        XmlException x when x.LineNumber > 0 => (x.LineNumber, x.LinePosition > 0 ? x.LinePosition : null),
        _ => (null, null),
    };

    private static string DescribeConversionError(Exception ex) => ex switch
    {
        JsonSerializationException or JsonReaderException => "변환 오류: " + StripPositionSuffix(ex.Message),
        XmlException => "XML 생성 오류: " + StripPositionSuffix(ex.Message),
        InvalidOperationException => "변환 오류: " + ex.Message,
        _ => $"알 수 없는 오류 ({ex.GetType().Name}): {ex.Message}",
    };

    private static string NormalizeNewLines(string s) => s.Replace("\r\n", "\n");
}
