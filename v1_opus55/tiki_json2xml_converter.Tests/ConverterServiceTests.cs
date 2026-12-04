using System.Xml.Linq;
using tiki_json2xml_converter.Models;
using tiki_json2xml_converter.Services;
using Newtonsoft.Json.Linq;

namespace tiki_json2xml_converter.Tests;

public class ConverterServiceTests
{
    private readonly ConverterService _sut = new();
    private static ConvertOptions Defaults => new();

    // ------------------------------------------------------------ 샘플 1: JSON → XML (단일 속성 루트, 속성, 배열)

    [Fact]
    public void Sample1_JsonToXml_SinglePropertyRoot_AttributeAndRepeatedItems()
    {
        const string json = """
            { "order": { "@id": "A100", "customer": "홍길동",
              "items": [ { "name": "펜", "qty": 2 }, { "name": "노트", "qty": 1 } ] } }
            """;

        var r = _sut.Convert(json, ConvertDirection.JsonToXml, Defaults);

        Assert.True(r.Success, r.Error);
        Assert.StartsWith(ConverterService.XmlDeclaration, r.Output);
        var doc = XDocument.Parse(r.Output);
        Assert.Equal("order", doc.Root!.Name.LocalName);
        Assert.Equal("A100", doc.Root.Attribute("id")?.Value);
        Assert.Contains("<order id=\"A100\">", r.Output);
        Assert.Equal("홍길동", doc.Root.Element("customer")?.Value);
        var items = doc.Root.Elements("items").ToList();
        Assert.Equal(2, items.Count);
        Assert.Equal("펜", items[0].Element("name")?.Value);
        Assert.Equal("1", items[1].Element("qty")?.Value);
    }

    // ------------------------------------------------------------ 샘플 2: 최상위 배열

    [Fact]
    public void Sample2_TopLevelArray_WrappedWithRootAndItem()
    {
        var opt = new ConvertOptions { IncludeXmlDeclaration = false, XmlIndentSize = 0 };

        var r = _sut.Convert("[1,2,3]", ConvertDirection.JsonToXml, opt);

        Assert.True(r.Success, r.Error);
        Assert.Equal("<root><item>1</item><item>2</item><item>3</item></root>", r.Output);
    }

    [Fact]
    public void Sample2_TopLevelArray_DefaultOptions_HasDeclarationAndIndent()
    {
        var r = _sut.Convert("[1,2,3]", ConvertDirection.JsonToXml, Defaults);

        Assert.True(r.Success, r.Error);
        Assert.Equal(
            ConverterService.XmlDeclaration + "\n<root>\n  <item>1</item>\n  <item>2</item>\n  <item>3</item>\n</root>",
            r.Output);
    }

    [Fact]
    public void JsonToXml_MultiPropertyObject_UsesRootOption()
    {
        var opt = new ConvertOptions { RootElementName = "data", IncludeXmlDeclaration = false, XmlIndentSize = 0 };

        var r = _sut.Convert("""{ "a": 1, "b": "x" }""", ConvertDirection.JsonToXml, opt);

        Assert.True(r.Success, r.Error);
        Assert.Equal("<data><a>1</a><b>x</b></data>", r.Output);
    }

    [Fact]
    public void JsonToXml_ScalarValue_WrappedWithRoot()
    {
        var opt = new ConvertOptions { IncludeXmlDeclaration = false, XmlIndentSize = 0 };

        var r = _sut.Convert("\"hello\"", ConvertDirection.JsonToXml, opt);

        Assert.True(r.Success, r.Error);
        Assert.Equal("<root>hello</root>", r.Output);
    }

    [Fact]
    public void JsonToXml_InvalidXmlNames_AreEncoded()
    {
        var opt = new ConvertOptions { IncludeXmlDeclaration = false, XmlIndentSize = 0 };

        var r = _sut.Convert("""{ "1st": "a", "first name": "b" }""", ConvertDirection.JsonToXml, opt);

        Assert.True(r.Success, r.Error);
        Assert.Equal("<root><_x0031_st>a</_x0031_st><first_x0020_name>b</first_x0020_name></root>", r.Output);
    }

    [Fact]
    public void JsonToXml_InvalidAttributeAndRootNames_AreEncoded()
    {
        var opt = new ConvertOptions { RootElementName = "my root", IncludeXmlDeclaration = false, XmlIndentSize = 0 };

        var r = _sut.Convert("""{ "a": { "@my attr": "1" }, "b": 2 }""", ConvertDirection.JsonToXml, opt);

        Assert.True(r.Success, r.Error);
        Assert.Equal("<my_x0020_root><a my_x0020_attr=\"1\" /><b>2</b></my_x0020_root>", r.Output);
    }

    [Theory]
    [InlineData("null", "<root></root>")]
    [InlineData("12.50", "<root>12.50</root>")]
    [InlineData("true", "<root>true</root>")]
    [InlineData("{}", "<root />")]
    [InlineData("[]", "<root />")]
    public void JsonToXml_EdgeValues(string json, string expected)
    {
        var opt = new ConvertOptions { IncludeXmlDeclaration = false, XmlIndentSize = 0 };

        var r = _sut.Convert(json, ConvertDirection.JsonToXml, opt);

        Assert.True(r.Success, r.Error);
        Assert.Equal(expected, r.Output);
    }

    [Fact]
    public void JsonToXml_SinglePropertyWithArrayValue_IsWrappedWithRoot()
    {
        var opt = new ConvertOptions { IncludeXmlDeclaration = false, XmlIndentSize = 0 };

        var r = _sut.Convert("""{ "v": [1, 2] }""", ConvertDirection.JsonToXml, opt);

        Assert.True(r.Success, r.Error);
        Assert.Equal("<root><v>1</v><v>2</v></root>", r.Output);
    }

    [Fact]
    public void JsonToXml_TextAndCData_FollowNewtonsoftRules()
    {
        var opt = new ConvertOptions { IncludeXmlDeclaration = false, XmlIndentSize = 0 };

        var r = _sut.Convert("""{ "p": { "@lang": "ko", "#text": "안녕" , "c": { "#cdata-section": "<b>" } } }""",
            ConvertDirection.JsonToXml, opt);

        Assert.True(r.Success, r.Error);
        Assert.Equal("<p lang=\"ko\">안녕<c><![CDATA[<b>]]></c></p>", r.Output);
    }

    [Fact]
    public void JsonToXml_WriteArrayAttribute_AddsJsonArrayAttribute()
    {
        var opt = new ConvertOptions { IncludeXmlDeclaration = false, XmlIndentSize = 0, WriteArrayAttribute = true };

        var r = _sut.Convert("""{ "list": { "v": [1] } }""", ConvertDirection.JsonToXml, opt);

        Assert.True(r.Success, r.Error);
        Assert.Contains("json:Array=\"true\"", r.Output);
    }

    [Fact]
    public void JsonToXml_DateLikeStrings_ArePreservedVerbatim()
    {
        var opt = new ConvertOptions { IncludeXmlDeclaration = false, XmlIndentSize = 0 };

        var r = _sut.Convert("""{ "d": "2024-01-02T03:04:05Z" }""", ConvertDirection.JsonToXml, opt);

        Assert.True(r.Success, r.Error);
        Assert.Equal("<d>2024-01-02T03:04:05Z</d>", r.Output);
    }

    // ------------------------------------------------------------ 샘플 3: XML → JSON

    private const string BookXml = """
        <?xml version="1.0" encoding="utf-8"?>
        <book isbn="123"><title>C#</title><price>15000</price><inStock>true</inStock></book>
        """;

    [Fact]
    public void Sample3_XmlToJson_AttributeAndNoDeclaration()
    {
        var r = _sut.Convert(BookXml, ConvertDirection.XmlToJson, Defaults);

        Assert.True(r.Success, r.Error);
        Assert.DoesNotContain("?xml", r.Output);
        Assert.Contains("\"@isbn\"", r.Output);
        var book = JObject.Parse(r.Output)["book"]!;
        Assert.Equal("123", (string?)book["@isbn"]);
        Assert.Equal(JTokenType.String, book["price"]!.Type);
        Assert.Equal(JTokenType.String, book["inStock"]!.Type);
    }

    [Fact]
    public void Sample3_XmlToJson_InferValueTypes_NumberAndBool()
    {
        var opt = new ConvertOptions { InferValueTypes = true };

        var r = _sut.Convert(BookXml, ConvertDirection.XmlToJson, opt);

        Assert.True(r.Success, r.Error);
        var book = JObject.Parse(r.Output)["book"]!;
        Assert.Equal(JTokenType.Integer, book["price"]!.Type);
        Assert.Equal(15000L, (long)book["price"]!);
        Assert.Equal(JTokenType.Boolean, book["inStock"]!.Type);
        Assert.True((bool)book["inStock"]!);
        Assert.Equal(JTokenType.String, book["title"]!.Type);
    }

    [Theory]
    [InlineData("007")]
    [InlineData("1234567890123456")]   // 16자리
    [InlineData("12a")]
    [InlineData("True")]
    [InlineData("")]
    public void InferValueTypes_KeepsAmbiguousValuesAsString(string value)
    {
        var token = ConverterService.InferValueTypes(new JObject { ["v"] = value });
        Assert.Equal(JTokenType.String, token["v"]!.Type);
    }

    [Theory]
    [InlineData("0", JTokenType.Integer)]
    [InlineData("-42", JTokenType.Integer)]
    [InlineData("3.14", JTokenType.Float)]
    [InlineData("123456789012345", JTokenType.Integer)]  // 15자리
    [InlineData("false", JTokenType.Boolean)]
    public void InferValueTypes_ConvertsNumbersAndBooleans(string value, JTokenType expected)
    {
        var token = ConverterService.InferValueTypes(new JObject { ["v"] = value });
        Assert.Equal(expected, token["v"]!.Type);
    }

    [Fact]
    public void XmlToJson_OmitRootObject_AndNoIndent()
    {
        var opt = new ConvertOptions { OmitRootObject = true, JsonIndent = false };

        var r = _sut.Convert("<a><b>1</b></a>", ConvertDirection.XmlToJson, opt);

        Assert.True(r.Success, r.Error);
        Assert.Equal("""{"b":"1"}""", r.Output);
    }

    [Fact]
    public void XmlToJson_RepeatedElements_BecomeArray_SingleBecomesValue()
    {
        var opt = new ConvertOptions { JsonIndent = false };

        var one = _sut.Convert("<r><i>1</i></r>", ConvertDirection.XmlToJson, opt);
        var two = _sut.Convert("<r><i>1</i><i>2</i></r>", ConvertDirection.XmlToJson, opt);

        Assert.Equal("""{"r":{"i":"1"}}""", one.Output);
        Assert.Equal("""{"r":{"i":["1","2"]}}""", two.Output);
    }

    // ------------------------------------------------------------ 샘플 4: 잘못된 입력 → 줄/열 오류

    [Fact]
    public void Sample4_InvalidJson_TrailingComma_ReturnsLineAndColumn()
    {
        var r = _sut.Convert("{ \"a\": 1, }", ConvertDirection.JsonToXml, Defaults);

        Assert.False(r.Success);
        Assert.Equal("", r.Output);
        Assert.NotNull(r.Error);
        Assert.Equal(1, r.Line);
        Assert.NotNull(r.Column);
        Assert.InRange(r.Column!.Value, 9, 12);
    }

    [Fact]
    public void Sample4_InvalidJson_Multiline_ReportsCorrectLine()
    {
        const string json = "{\n  \"a\": 1,\n  \"b\": tru\n}";

        var r = _sut.Convert(json, ConvertDirection.JsonToXml, Defaults);

        Assert.False(r.Success);
        Assert.Equal(3, r.Line);
        Assert.NotNull(r.Column);
    }

    [Fact]
    public void Sample4_UnclosedXmlTag_ReturnsLineAndColumn()
    {
        const string xml = "<root>\n  <a>1</a>\n  <b>2\n</root>";

        var r = _sut.Convert(xml, ConvertDirection.XmlToJson, Defaults);

        Assert.False(r.Success);
        Assert.Equal("", r.Output);
        Assert.StartsWith("XML 파싱 오류", r.Error);
        Assert.NotNull(r.Line);
        Assert.NotNull(r.Column);
        Assert.Equal(4, r.Line);
    }

    [Fact]
    public void Sample4_UnclosedXmlRoot_DoesNotThrow()
    {
        var r = _sut.Convert("<a><b>x</b>", ConvertDirection.XmlToJson, Defaults);

        Assert.False(r.Success);
        Assert.NotNull(r.Line);
    }

    [Fact]
    public void EmptySource_ReturnsFailureWithoutThrowing()
    {
        var r = _sut.Convert("   ", ConvertDirection.JsonToXml, Defaults);

        Assert.False(r.Success);
        Assert.Equal("원문을 입력하세요.", r.Error);
    }

    // ------------------------------------------------------------ 샘플 5: DTD 거부 (XXE 방지)

    [Fact]
    public void Sample5_XmlWithDtd_IsRejected()
    {
        const string xml = """
            <?xml version="1.0"?>
            <!DOCTYPE foo [ <!ENTITY xxe SYSTEM "file:///c:/windows/win.ini"> ]>
            <foo>&xxe;</foo>
            """;

        var r = _sut.Convert(xml, ConvertDirection.XmlToJson, Defaults);

        Assert.False(r.Success);
        Assert.Contains("DTD", r.Error);
        Assert.DoesNotContain("fonts", r.Output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Sample5_PrettyXmlWithDtd_IsRejected()
    {
        var ex = Assert.Throws<SourceFormatException>(() =>
            _sut.Pretty("<!DOCTYPE a [<!ENTITY e \"x\">]><a>&e;</a>", ConvertDirection.XmlToJson));
        Assert.Contains("DTD", ex.Message);
    }

    // ------------------------------------------------------------ Pretty / Minify

    [Fact]
    public void PrettyAndMinify_Json()
    {
        var pretty = _sut.Pretty("""{"a":[1,2],"b":{"c":"홍"}}""", ConvertDirection.JsonToXml);
        Assert.Contains("\n  \"a\": [", pretty);

        var min = _sut.Minify(pretty, ConvertDirection.JsonToXml);
        Assert.Equal("""{"a":[1,2],"b":{"c":"홍"}}""", min);
    }

    [Fact]
    public void PrettyAndMinify_Xml_KeepsDeclaration()
    {
        const string xml = "<?xml version=\"1.0\" encoding=\"utf-8\"?><a><b>1</b></a>";

        var pretty = _sut.Pretty(xml, ConvertDirection.XmlToJson);
        Assert.Equal("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<a>\n  <b>1</b>\n</a>", pretty);

        var min = _sut.Minify(pretty, ConvertDirection.XmlToJson);
        Assert.Equal(xml, min);
    }

    [Fact]
    public void Pretty_InvalidJson_ThrowsSourceFormatExceptionWithPosition()
    {
        var ex = Assert.Throws<SourceFormatException>(() => _sut.Pretty("{ \"a\": 1, }", ConvertDirection.JsonToXml));
        Assert.Equal(1, ex.Line);
        Assert.NotNull(ex.Column);
    }

    // ------------------------------------------------------------ 왕복

    [Fact]
    public void RoundTrip_JsonToXmlToJson_PreservesStructure()
    {
        const string json = """{ "order": { "@id": "A100", "items": [ { "n": "펜" }, { "n": "노트" } ] } }""";
        var opt = new ConvertOptions { JsonIndent = false };

        var xml = _sut.Convert(json, ConvertDirection.JsonToXml, opt);
        var back = _sut.Convert(xml.Output, ConvertDirection.XmlToJson, opt);

        Assert.True(back.Success, back.Error);
        Assert.True(JToken.DeepEquals(JToken.Parse(json), JToken.Parse(back.Output)));
    }
}
