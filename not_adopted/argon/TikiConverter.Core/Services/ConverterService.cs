using System.Xml;
using System.Xml.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TikiConverter.Core.Models;
using TikiConverter.Core.Services.Interfaces;
using Formatting = Newtonsoft.Json.Formatting;

namespace TikiConverter.Core.Services;

/// <summary>
/// Newtonsoft.Json 및 System.Xml.Linq 기반 JSON ↔ XML 양방향 변환 엔진
/// </summary>
public sealed class ConverterService : IConverterService
{
    public DetectedFormat DetectFormat(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return DetectedFormat.Unknown;

        var trimmed = input.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
        if (trimmed.StartsWith('{') || trimmed.StartsWith('['))
            return DetectedFormat.Json;

        if (trimmed.StartsWith('<'))
            return DetectedFormat.Xml;

        return DetectedFormat.Unknown;
    }

    public ConvertResult Convert(string? input, ConvertOptions options)
    {
        if (string.IsNullOrWhiteSpace(input))
            return ConvertResult.Failure("변환할 원본 데이터를 입력해 주세요.");

        var detected = DetectFormat(input);
        var direction = options.Direction;

        if (direction == ConvertDirection.Auto)
        {
            direction = detected switch
            {
                DetectedFormat.Json => ConvertDirection.JsonToXml,
                DetectedFormat.Xml => ConvertDirection.XmlToJson,
                _ => ConvertDirection.Auto
            };
        }

        return direction switch
        {
            ConvertDirection.JsonToXml => ConvertJsonToXml(input, options),
            ConvertDirection.XmlToJson => ConvertXmlToJson(input, options),
            _ => ConvertResult.Failure("입력 데이터의 포맷(JSON 또는 XML)을 자동으로 감지할 수 없습니다. 변환 방향을 직접 선택하거나 유효한 데이터를 입력하세요.")
        };
    }

    public ConvertResult Format(string? input, DetectedFormat formatHint = DetectedFormat.Unknown)
    {
        return TransformFormatting(input, formatHint, indent: true);
    }

    public ConvertResult Minify(string? input, DetectedFormat formatHint = DetectedFormat.Unknown)
    {
        return TransformFormatting(input, formatHint, indent: false);
    }

    public string GetSampleJson() => """
        {
          "orderId": "ORD-2026-1203",
          "customer": {
            "name": "김티키",
            "tier": "VIP"
          },
          "items": [
            {
              "sku": "TIKI-001",
              "name": "무선 키보드",
              "qty": 1,
              "price": 89000
            },
            {
              "sku": "TIKI-002",
              "name": "USB-C 허브",
              "qty": 2,
              "price": 35000
            }
          ],
          "paid": true
        }
        """;

    public string GetSampleXml() => """
        <Order id="ORD-2026-1203" status="confirmed">
          <Customer tier="VIP">김티키</Customer>
          <Items>
            <Item sku="TIKI-001">
              <Name>무선 키보드</Name>
              <Qty>1</Qty>
              <Price>89000</Price>
            </Item>
            <Item sku="TIKI-002">
              <Name>USB-C 허브</Name>
              <Qty>2</Qty>
              <Price>35000</Price>
            </Item>
          </Items>
          <Paid>true</Paid>
        </Order>
        """;

    private static ConvertResult ConvertJsonToXml(string input, ConvertOptions options)
    {
        var rootName = string.IsNullOrWhiteSpace(options.RootElementName)
            ? "Root"
            : options.RootElementName.Trim();

        try
        {
            XmlConvert.VerifyName(rootName);
        }
        catch (XmlException)
        {
            return ConvertResult.Failure(
                $"루트 노드명 '{rootName}'은(는) 유효한 XML 엘리먼트 이름이 아닙니다.",
                DetectedFormat.Json);
        }

        try
        {
            var token = JToken.Parse(input);
            string jsonForXml;

            // 배열(JArray) 또는 단일 값(JValue)으로 시작하는 JSON은 루트 노드로 감싸서 변환 오류 방지
            if (token is JArray)
            {
                var wrapper = new JObject { ["Item"] = token };
                jsonForXml = wrapper.ToString(Formatting.None);
            }
            else if (token is JValue)
            {
                var wrapper = new JObject { ["Value"] = token };
                jsonForXml = wrapper.ToString(Formatting.None);
            }
            else
            {
                jsonForXml = token.ToString(Formatting.None);
            }

            var xmlDoc = JsonConvert.DeserializeXmlNode(jsonForXml, rootName);
            if (xmlDoc is null)
                return ConvertResult.Failure("JSON을 XML로 변환하지 못했습니다.", DetectedFormat.Json);

            var xDoc = XDocument.Parse(xmlDoc.OuterXml);
            var saveOptions = options.PrettyPrint ? SaveOptions.None : SaveOptions.DisableFormatting;
            var output = xDoc.ToString(saveOptions);

            return ConvertResult.Success(output, DetectedFormat.Json, DetectedFormat.Xml);
        }
        catch (JsonReaderException ex)
        {
            return ConvertResult.Failure(
                $"JSON 문법 오류: {ex.Message}",
                DetectedFormat.Json,
                ex.LineNumber,
                ex.LinePosition);
        }
        catch (JsonSerializationException ex)
        {
            return ConvertResult.Failure($"JSON 변환 오류: {ex.Message}", DetectedFormat.Json);
        }
        catch (Exception ex)
        {
            return ConvertResult.Failure($"변환 중 예기치 않은 오류가 발생했습니다: {ex.Message}", DetectedFormat.Json);
        }
    }

    private static ConvertResult ConvertXmlToJson(string input, ConvertOptions options)
    {
        try
        {
            var xDoc = XDocument.Parse(input, LoadOptions.SetLineInfo);
            var formatting = options.PrettyPrint ? Formatting.Indented : Formatting.None;
            var json = JsonConvert.SerializeXNode(xDoc, formatting, omitRootObject: false);

            return ConvertResult.Success(json, DetectedFormat.Xml, DetectedFormat.Json);
        }
        catch (XmlException ex)
        {
            return ConvertResult.Failure(
                $"XML 문법 오류: {ex.Message}",
                DetectedFormat.Xml,
                ex.LineNumber,
                ex.LinePosition);
        }
        catch (Exception ex)
        {
            return ConvertResult.Failure($"변환 중 예기치 않은 오류가 발생했습니다: {ex.Message}", DetectedFormat.Xml);
        }
    }

    private ConvertResult TransformFormatting(string? input, DetectedFormat formatHint, bool indent)
    {
        if (string.IsNullOrWhiteSpace(input))
            return ConvertResult.Failure("포맷팅할 데이터가 비어 있습니다.");

        var format = formatHint == DetectedFormat.Unknown ? DetectFormat(input) : formatHint;
        if (format == DetectedFormat.Unknown)
            return ConvertResult.Failure("JSON 또는 XML 형식을 인식할 수 없습니다.");

        if (format == DetectedFormat.Json)
        {
            try
            {
                var token = JToken.Parse(input);
                var formatted = token.ToString(indent ? Formatting.Indented : Formatting.None);
                return ConvertResult.Success(formatted, DetectedFormat.Json, DetectedFormat.Json);
            }
            catch (JsonReaderException ex)
            {
                return ConvertResult.Failure($"JSON 문법 오류: {ex.Message}", DetectedFormat.Json, ex.LineNumber, ex.LinePosition);
            }
        }

        try
        {
            var xDoc = XDocument.Parse(input, LoadOptions.SetLineInfo);
            var formatted = xDoc.ToString(indent ? SaveOptions.None : SaveOptions.DisableFormatting);
            return ConvertResult.Success(formatted, DetectedFormat.Xml, DetectedFormat.Xml);
        }
        catch (XmlException ex)
        {
            return ConvertResult.Failure($"XML 문법 오류: {ex.Message}", DetectedFormat.Xml, ex.LineNumber, ex.LinePosition);
        }
    }
}
