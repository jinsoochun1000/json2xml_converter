using System.Text;
using System.Xml;
using System.Xml.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using TikiConverter.Core.Models;
using Formatting = Newtonsoft.Json.Formatting;

namespace TikiConverter.Core.Services;

/// <summary>
/// Newtonsoft.Json 의 XmlNodeConverter 기반 JSON ↔ XML 변환기.
/// <list type="bullet">
/// <item>JSON → XML: 배열/원시값/다중 키로 시작하는 JSON 은 RootName 으로 감싼다.
///   XML 이름으로 쓸 수 없는 키(공백, 숫자 시작 등)는 XmlConvert.EncodeName 으로 인코딩(<c>_x0020_</c>)한다.</item>
/// <item>XML → JSON: 속성은 <c>@name</c>, 텍스트 노드는 <c>#text</c>, CDATA 는 <c>#cdata-section</c> 으로 보존되며
///   인코딩된 이름은 원래 이름으로 복원한다.</item>
/// </list>
/// </summary>
public sealed class ConverterService : IConverterService
{
    private static readonly XmlReaderSettings SafeXmlReaderSettings = new()
    {
        // XXE 방지: DTD 는 무시하고 외부 리소스를 해석하지 않는다.
        DtdProcessing = DtdProcessing.Ignore,
        XmlResolver = null,
        // 들여쓰기용 공백 노드는 버린다 (xml:space="preserve" 의 유의미한 공백은 유지됨).
        IgnoreWhitespace = true,
    };

    public DataFormat DetectFormat(string? input)
    {
        if (string.IsNullOrEmpty(input)) return DataFormat.Unknown;

        foreach (var ch in input)
        {
            if (char.IsWhiteSpace(ch) || ch == '﻿') continue;
            return ch switch
            {
                '{' or '[' => DataFormat.Json,
                '<' => DataFormat.Xml,
                _ => DataFormat.Unknown,
            };
        }
        return DataFormat.Unknown;
    }

    public ConvertResult Convert(string? input, ConvertDirection direction, ConvertOptions options)
    {
        if (string.IsNullOrWhiteSpace(input))
            return ConvertResult.Fail(new ConvertError("변환할 원본 데이터를 입력하세요."), direction);

        var detected = DetectFormat(input);

        if (direction == ConvertDirection.Auto)
        {
            return detected switch
            {
                DataFormat.Json => JsonToXml(input, options),
                DataFormat.Xml => XmlToJson(input, options),
                _ => ConvertResult.Fail(new ConvertError(
                    "입력 포맷을 감지할 수 없습니다. JSON 은 '{' 또는 '[' 로, XML 은 '<' 로 시작해야 합니다.", 1, 1)),
            };
        }

        // 명시적 방향과 실제 입력이 어긋나면 파서 오류 대신 친절한 안내를 준다.
        if (direction == ConvertDirection.JsonToXml && detected == DataFormat.Xml)
            return ConvertResult.Fail(new ConvertError("입력이 XML 로 보입니다. 변환 방향을 'XML → JSON' 또는 '자동 감지'로 바꾸세요.", 1, 1), direction);
        if (direction == ConvertDirection.XmlToJson && detected == DataFormat.Json)
            return ConvertResult.Fail(new ConvertError("입력이 JSON 으로 보입니다. 변환 방향을 'JSON → XML' 또는 '자동 감지'로 바꾸세요.", 1, 1), direction);

        return direction == ConvertDirection.JsonToXml ? JsonToXml(input, options) : XmlToJson(input, options);
    }

    // ───────────────────────────── JSON → XML ─────────────────────────────

    public ConvertResult JsonToXml(string json, ConvertOptions options)
    {
        const ConvertDirection dir = ConvertDirection.JsonToXml;

        var rootName = string.IsNullOrWhiteSpace(options.RootName) ? ConvertOptions.DefaultRootName : options.RootName.Trim();
        try
        {
            XmlConvert.VerifyName(rootName);
        }
        catch (XmlException)
        {
            return ConvertResult.Fail(new ConvertError($"루트 노드명 '{rootName}' 은(는) 올바른 XML 엘리먼트 이름이 아닙니다."), dir);
        }

        JToken token;
        try
        {
            token = ParseJson(json);
        }
        catch (JsonReaderException ex)
        {
            return ConvertResult.Fail(JsonError(ex), dir);
        }

        try
        {
            var (container, deserializeRoot) = PrepareJsonForXml(token, rootName, options.AlwaysWrapRoot);
            EncodeXmlNames(container);

            var serializer = JsonSerializer.Create(new JsonSerializerSettings
            {
                DateParseHandling = DateParseHandling.None,
                Converters = { new XmlNodeConverter { DeserializeRootElementName = deserializeRoot } },
            });

            using var reader = container.CreateReader();
            var doc = serializer.Deserialize<XmlDocument>(reader)
                      ?? throw new JsonSerializationException("XML 문서를 생성하지 못했습니다.");

            return ConvertResult.Ok(WriteXml(doc, options), dir);
        }
        catch (Exception ex) when (ex is JsonException or XmlException or InvalidOperationException or ArgumentException)
        {
            return ConvertResult.Fail(new ConvertError($"XML 변환 실패: {ex.Message}"), dir);
        }
    }

    /// <summary>
    /// XmlNodeConverter 는 단일 루트 객체만 받으므로 입력 형태에 맞게 감싼다.
    /// 반환값의 루트 이름이 null 이면 JSON 의 유일한 키를 루트로 사용한다.
    /// </summary>
    private static (JObject Container, string? Root) PrepareJsonForXml(JToken token, string rootName, bool alwaysWrap)
    {
        switch (token)
        {
            case JObject obj:
                // XML → JSON 결과를 다시 넣었을 때의 "?xml" 선언 키는 버린다 (선언은 직접 생성).
                obj.Property("?xml")?.Remove();
                obj.Property("!DOCTYPE")?.Remove();

                if (!alwaysWrap
                    && obj.Count == 1
                    && obj.First is JProperty { Value: JObject } single
                    && single.Name.Length > 0
                    && !IsSpecialJsonName(single.Name))
                {
                    return (obj, null);
                }
                return (obj, rootName);

            case JArray arr:
                return (new JObject { [ConvertOptions.DefaultArrayItemName] = arr }, rootName);

            default: // 원시값(문자열/숫자/불리언/null)
                var obj2 = new JObject();
                if (token.Type != JTokenType.Null) obj2["#text"] = token;
                return (obj2, rootName);
        }
    }

    private static bool IsSpecialJsonName(string name) => name[0] is '@' or '#' or '$' or '?' or '!';

    /// <summary>
    /// 빈 키("" / "@")는 XML 이름이 될 수 없으므로 "_" 로 바꾼다.
    /// 공백·숫자 시작 등 그 밖의 잘못된 이름은 XmlNodeConverter 가 XmlConvert.EncodeName 으로 _xHHHH_ 인코딩한다.
    /// </summary>
    private static void EncodeXmlNames(JToken token)
    {
        switch (token)
        {
            case JObject obj:
                foreach (var prop in obj.Properties().ToList())
                {
                    EncodeXmlNames(prop.Value);
                    if (prop.Name is "" or "@")
                        prop.Replace(new JProperty(prop.Name + "_", prop.Value));
                }
                break;
            case JArray arr:
                foreach (var item in arr) EncodeXmlNames(item);
                break;
        }
    }

    private static string WriteXml(XmlDocument doc, ConvertOptions options)
    {
        var sb = new StringBuilder();
        if (options.IncludeXmlDeclaration)
        {
            sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            if (options.Indent) sb.Append('\n');
        }

        var settings = new XmlWriterSettings
        {
            Indent = options.Indent,
            IndentChars = "  ",
            NewLineChars = "\n",
            NewLineHandling = NewLineHandling.Replace,
            OmitXmlDeclaration = true,
            ConformanceLevel = ConformanceLevel.Fragment,
        };

        using (var writer = XmlWriter.Create(sb, settings))
        {
            foreach (XmlNode node in doc.ChildNodes)
            {
                if (node is XmlDeclaration) continue;
                node.WriteTo(writer);
            }
        }
        return sb.ToString();
    }

    // ───────────────────────────── XML → JSON ─────────────────────────────

    public ConvertResult XmlToJson(string xml, ConvertOptions options)
    {
        const ConvertDirection dir = ConvertDirection.XmlToJson;

        XDocument doc;
        try
        {
            doc = ParseXml(xml);
        }
        catch (XmlException ex)
        {
            return ConvertResult.Fail(XmlError(ex), dir);
        }

        if (doc.Root is null)
            return ConvertResult.Fail(new ConvertError("XML 루트 엘리먼트가 없습니다."), dir);

        try
        {
            var serializer = JsonSerializer.Create(new JsonSerializerSettings
            {
                Converters = { new XmlNodeConverter { OmitRootObject = options.OmitRootOnXmlToJson } },
            });

            var token = JToken.FromObject(doc.Root, serializer);
            token = DecodeXmlNames(token);

            return ConvertResult.Ok(token.ToString(options.Indent ? Formatting.Indented : Formatting.None), dir);
        }
        catch (Exception ex) when (ex is JsonException or XmlException or InvalidOperationException or ArgumentException)
        {
            return ConvertResult.Fail(new ConvertError($"JSON 변환 실패: {ex.Message}"), dir);
        }
    }

    /// <summary>JSON → XML 에서 인코딩했던 _xHHHH_ 이름을 원래 문자로 되돌린다.</summary>
    private static JToken DecodeXmlNames(JToken token)
    {
        switch (token)
        {
            case JObject obj:
                foreach (var prop in obj.Properties().ToList())
                {
                    var newValue = DecodeXmlNames(prop.Value);
                    var decoded = DecodeJsonKey(prop.Name);
                    if (decoded != prop.Name || !ReferenceEquals(newValue, prop.Value))
                        prop.Replace(new JProperty(decoded, newValue));
                }
                return obj;
            case JArray arr:
                for (var i = 0; i < arr.Count; i++)
                {
                    var newItem = DecodeXmlNames(arr[i]);
                    if (!ReferenceEquals(newItem, arr[i])) arr[i] = newItem;
                }
                return arr;
            default:
                return token;
        }
    }

    private static string DecodeJsonKey(string name)
    {
        if (!name.Contains("_x", StringComparison.Ordinal)) return name;
        if (name[0] == '@') return "@" + XmlConvert.DecodeName(name[1..]);
        return XmlConvert.DecodeName(name);
    }

    // ───────────────────────────── 포맷팅 / 압축 ─────────────────────────────

    public FormatResult Beautify(string? input) => Reformat(input, indent: true);

    public FormatResult Minify(string? input) => Reformat(input, indent: false);

    private FormatResult Reformat(string? input, bool indent)
    {
        var format = DetectFormat(input);
        if (string.IsNullOrWhiteSpace(input) || format == DataFormat.Unknown)
            return new FormatResult(false, input ?? string.Empty, format,
                new ConvertError("JSON 또는 XML 데이터가 아니어서 정렬할 수 없습니다."));

        if (format == DataFormat.Json)
        {
            try
            {
                var token = ParseJson(input);
                return new FormatResult(true, token.ToString(indent ? Formatting.Indented : Formatting.None), format);
            }
            catch (JsonReaderException ex)
            {
                return new FormatResult(false, input, format, JsonError(ex));
            }
        }

        try
        {
            var doc = ParseXml(input);
            var body = doc.ToString(indent ? SaveOptions.None : SaveOptions.DisableFormatting);
            var output = doc.Declaration is null ? body : doc.Declaration + (indent ? "\n" : string.Empty) + body;
            return new FormatResult(true, output.Replace("\r\n", "\n"), format);
        }
        catch (XmlException ex)
        {
            return new FormatResult(false, input, format, XmlError(ex));
        }
    }

    // ───────────────────────────── 파서 공통 ─────────────────────────────

    /// <summary>
    /// 날짜/실수 값이 변형되지 않도록 원문 보존 옵션으로 JSON 을 읽는다.
    /// (DateParseHandling.None: "2024-01-01T00:00:00" 문자열 유지, FloatParseHandling.Decimal: 1.10 → 1.10)
    /// </summary>
    private static JToken ParseJson(string json)
    {
        using var reader = new JsonTextReader(new StringReader(json.TrimStart('﻿')))
        {
            DateParseHandling = DateParseHandling.None,
            FloatParseHandling = FloatParseHandling.Decimal,
        };

        var token = JToken.ReadFrom(reader, new JsonLoadSettings
        {
            CommentHandling = CommentHandling.Ignore,
            LineInfoHandling = LineInfoHandling.Load,
            DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error,
        });

        // 최상위 값 뒤에 남은 내용이 있으면 오류 (예: "{} {}")
        while (reader.Read())
        {
            if (reader.TokenType != JsonToken.Comment)
                throw JsonReaderExceptionAt(reader, "JSON 최상위 값 뒤에 추가 데이터가 있습니다.");
        }

        return token;
    }

    private static JsonReaderException JsonReaderExceptionAt(JsonTextReader reader, string message) =>
        new(message, reader.Path, reader.LineNumber, reader.LinePosition, null);

    private static XDocument ParseXml(string xml)
    {
        // <?xml ...?> 선언 앞의 공백은 XML 규격상 오류이므로 제거하되, 오류 위치는 원문 기준으로 보정한다.
        var body = xml.TrimStart('﻿', ' ', '\t', '\r', '\n');
        var prefix = xml[..^body.Length];
        var lineOffset = prefix.Count(c => c == '\n');
        var columnOffset = prefix.Length - (prefix.LastIndexOf('\n') + 1);

        try
        {
            using var reader = XmlReader.Create(new StringReader(body), SafeXmlReaderSettings);
            return XDocument.Load(reader, LoadOptions.SetLineInfo);
        }
        catch (XmlException ex) when (prefix.Length > 0 && ex.LineNumber > 0)
        {
            var line = ex.LineNumber + lineOffset;
            var column = ex.LineNumber == 1 ? ex.LinePosition + columnOffset : ex.LinePosition;
            throw new XmlException(StripXmlPosition(ex.Message), ex, line, column);
        }
    }

    /// <summary>XmlException 메시지 끝의 "Line n, position m." 꼴 위치 문구를 제거한다 (위치는 별도 표시).</summary>
    private static string StripXmlPosition(string message)
    {
        var idx = message.LastIndexOf(" Line ", StringComparison.Ordinal);
        if (idx < 0) idx = message.LastIndexOf(" 줄 ", StringComparison.Ordinal);
        return idx > 0 ? message[..idx] : message;
    }

    private static ConvertError JsonError(JsonReaderException ex) =>
        ex.LineNumber > 0
            ? new($"JSON 구문 오류: {ex.Message}", ex.LineNumber, Math.Max(1, ex.LinePosition))
            : new($"JSON 구문 오류: {ex.Message}");

    private static ConvertError XmlError(XmlException ex) =>
        ex.LineNumber > 0
            ? new($"XML 구문 오류: {ex.Message}", ex.LineNumber, Math.Max(1, ex.LinePosition))
            : new($"XML 구문 오류: {ex.Message}");
}
