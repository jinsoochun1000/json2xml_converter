using System.Xml.Linq;
using Newtonsoft.Json.Linq;
using TikiConverter.Core.Models;
using TikiConverter.Core.Services;

namespace TikiConverter.Core.Tests;

public class ConverterServiceTests
{
    private readonly ConverterService _sut = new();
    private static readonly ConvertOptions Defaults = new();

    [Theory]
    [InlineData("{\"a\":1}", DataFormat.Json)]
    [InlineData("  \n [1,2]", DataFormat.Json)]
    [InlineData("\uFEFF<root/>", DataFormat.Xml)]
    [InlineData("hello", DataFormat.Unknown)]
    [InlineData("", DataFormat.Unknown)]
    [InlineData(null, DataFormat.Unknown)]
    public void DetectFormat(string? input, DataFormat expected) => Assert.Equal(expected, _sut.DetectFormat(input));

    [Fact]
    public void JsonToXml_SingleRootObject_UsesItsKeyAsRoot()
    {
        var r = _sut.JsonToXml("{\"order\":{\"id\":1,\"name\":\"A\"}}", Defaults);

        Assert.True(r.Success, r.Error?.Message);
        var x = XDocument.Parse(r.Output);
        Assert.Equal("order", x.Root!.Name.LocalName);
        Assert.Equal("1", x.Root.Element("id")!.Value);
        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", r.Output);
    }

    [Fact]
    public void JsonToXml_AlwaysWrapRoot_WrapsSingleRoot()
    {
        var r = _sut.JsonToXml("{\"order\":{\"id\":1}}", Defaults with { AlwaysWrapRoot = true, RootName = "Data" });

        Assert.True(r.Success, r.Error?.Message);
        var x = XDocument.Parse(r.Output);
        Assert.Equal("Data", x.Root!.Name.LocalName);
        Assert.Equal("1", x.Root.Element("order")!.Element("id")!.Value);
    }

    [Fact]
    public void JsonToXml_MultipleRootKeys_WrappedWithRootName()
    {
        var r = _sut.JsonToXml("{\"a\":1,\"b\":{\"c\":true}}", Defaults);

        Assert.True(r.Success, r.Error?.Message);
        var x = XDocument.Parse(r.Output);
        Assert.Equal("Root", x.Root!.Name.LocalName);
        Assert.Equal("1", x.Root.Element("a")!.Value);
        Assert.Equal("true", x.Root.Element("b")!.Element("c")!.Value);
    }

    [Fact]
    public void JsonToXml_TopLevelArray_WrappedAsItems()
    {
        var r = _sut.JsonToXml("[{\"id\":1},{\"id\":2},3]", Defaults with { RootName = "Orders" });

        Assert.True(r.Success, r.Error?.Message);
        var x = XDocument.Parse(r.Output);
        Assert.Equal("Orders", x.Root!.Name.LocalName);
        Assert.Equal(3, x.Root.Elements("Item").Count());
    }

    [Theory]
    [InlineData("\"hello\"", "hello")]
    [InlineData("42", "42")]
    public void JsonToXml_Primitive_BecomesRootText(string json, string expected)
    {
        // DetectFormat 은 Unknown 이지만 명시 호출 시 원시값도 변환되어야 한다.
        var r = _sut.JsonToXml(json, Defaults);
        Assert.True(r.Success, r.Error?.Message);
        Assert.Equal(expected, XDocument.Parse(r.Output).Root!.Value);
    }

    [Fact]
    public void JsonToXml_AttributesAndText_Mapped()
    {
        var r = _sut.JsonToXml("{\"book\":{\"@id\":\"b1\",\"#text\":\"Title\"}}", Defaults);

        Assert.True(r.Success, r.Error?.Message);
        var root = XDocument.Parse(r.Output).Root!;
        Assert.Equal("b1", root.Attribute("id")!.Value);
        Assert.Equal("Title", root.Value);
    }

    [Fact]
    public void JsonToXml_InvalidXmlNames_AreEncoded_AndRoundTrip()
    {
        const string json = "{\"first name\":\"Kim\",\"1st\":\"x\",\"\":\"empty\"}";
        var toXml = _sut.JsonToXml(json, Defaults);
        Assert.True(toXml.Success, toXml.Error?.Message);
        Assert.Contains("first_x0020_name", toXml.Output);

        var back = _sut.XmlToJson(toXml.Output, Defaults with { OmitRootOnXmlToJson = true });
        Assert.True(back.Success, back.Error?.Message);
        var obj = JObject.Parse(back.Output);
        Assert.Equal("Kim", (string?)obj["first name"]);
        Assert.Equal("x", (string?)obj["1st"]);
    }

    [Fact]
    public void JsonToXml_PreservesDateAndDecimalText()
    {
        var r = _sut.JsonToXml("{\"r\":{\"d\":\"2024-01-02T03:04:05+09:00\",\"n\":1.10}}", Defaults);

        Assert.True(r.Success, r.Error?.Message);
        var root = XDocument.Parse(r.Output).Root!;
        Assert.Equal("2024-01-02T03:04:05+09:00", root.Element("d")!.Value);
        Assert.Equal("1.10", root.Element("n")!.Value);
    }

    [Fact]
    public void JsonToXml_NestedArrays_DoNotCrash()
    {
        var r = _sut.JsonToXml("{\"m\":[[1,2],[3]]}", Defaults);
        // 성공하거나, 실패하더라도 예외 없이 오류 결과를 돌려줘야 한다.
        Assert.True(r.Success || r.Error is not null);
    }

    [Fact]
    public void JsonToXml_SyntaxError_ReportsLineAndColumn()
    {
        var r = _sut.JsonToXml("{\n  \"a\": 1,\n  \"b\": \n}", Defaults);

        Assert.False(r.Success);
        Assert.NotNull(r.Error);
        Assert.Equal(4, r.Error!.Line);
        Assert.NotNull(r.Error.Column);
    }

    [Fact]
    public void JsonToXml_TrailingContent_IsError()
    {
        var r = _sut.JsonToXml("{\"a\":1} {\"b\":2}", Defaults);
        Assert.False(r.Success);
        Assert.Equal(1, r.Error!.Line);
    }

    [Fact]
    public void JsonToXml_InvalidRootName_IsError()
    {
        var r = _sut.JsonToXml("[1]", Defaults with { RootName = "1 bad" });
        Assert.False(r.Success);
        Assert.Contains("루트", r.Error!.Message);
    }

    [Fact]
    public void JsonToXml_NoDeclaration_NoIndent()
    {
        var r = _sut.JsonToXml("{\"a\":{\"b\":1}}", Defaults with { IncludeXmlDeclaration = false, Indent = false });
        Assert.Equal("<a><b>1</b></a>", r.Output);
    }

    [Fact]
    public void XmlToJson_AttributesTextAndCdata_Preserved()
    {
        const string xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <catalog version="2">
              <book id="b1" lang="ko">자료구조<![CDATA[<raw>]]></book>
              <book id="b2">알고리즘</book>
            </catalog>
            """;

        var r = _sut.XmlToJson(xml, Defaults);

        Assert.True(r.Success, r.Error?.Message);
        var obj = JObject.Parse(r.Output);
        Assert.Null(obj["?xml"]);
        Assert.Equal("2", (string?)obj["catalog"]!["@version"]);
        var books = (JArray)obj["catalog"]!["book"]!;
        Assert.Equal(2, books.Count);
        Assert.Equal("b1", (string?)books[0]["@id"]);
        Assert.Equal("자료구조", (string?)books[0]["#text"]);
        Assert.Equal("<raw>", (string?)books[0]["#cdata-section"]);
    }

    [Fact]
    public void XmlToJson_OmitRoot()
    {
        var r = _sut.XmlToJson("<Root><a>1</a><b>2</b></Root>", Defaults with { OmitRootOnXmlToJson = true, Indent = false });
        Assert.True(r.Success, r.Error?.Message);
        Assert.Equal("{\"a\":\"1\",\"b\":\"2\"}", r.Output);
    }

    [Fact]
    public void XmlToJson_SyntaxError_ReportsLineAndColumn()
    {
        var r = _sut.XmlToJson("<a>\n  <b>\n</a>", Defaults);

        Assert.False(r.Success);
        Assert.Equal(3, r.Error!.Line);
        Assert.NotNull(r.Error.Column);
    }

    [Fact]
    public void XmlToJson_LeadingBlankLinesBeforeDeclaration_LinesStayAccurate()
    {
        var ok = _sut.XmlToJson("\n\n<?xml version=\"1.0\"?><a>1</a>", Defaults);
        Assert.True(ok.Success, ok.Error?.Message);

        var bad = _sut.XmlToJson("\n\n<a>\n<b></a>", Defaults);
        Assert.False(bad.Success);
        Assert.Equal(4, bad.Error!.Line);
    }

    [Fact]
    public void XmlToJson_ExternalEntity_IsNotResolved()
    {
        const string xml = """
            <?xml version="1.0"?>
            <!DOCTYPE r [ <!ENTITY xxe SYSTEM "file:///c:/windows/win.ini"> ]>
            <r>&xxe;</r>
            """;
        var r = _sut.XmlToJson(xml, Defaults);
        Assert.DoesNotContain("[fonts]", r.Output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RoundTrip_JsonXmlJson_KeepsStructure()
    {
        const string json = "{\"order\":{\"@no\":\"A-1\",\"items\":[{\"sku\":\"x\"},{\"sku\":\"y\"}],\"memo\":\"hi\"}}";
        var xml = _sut.Convert(json, ConvertDirection.Auto, Defaults);
        Assert.Equal(ConvertDirection.JsonToXml, xml.Direction);

        var back = _sut.Convert(xml.Output, ConvertDirection.Auto, Defaults);
        Assert.True(back.Success, back.Error?.Message);
        Assert.Equal(ConvertDirection.XmlToJson, back.Direction);
        Assert.True(JToken.DeepEquals(JObject.Parse(json), JObject.Parse(back.Output)), back.Output);
    }

    [Fact]
    public void JsonToXml_AcceptsXmlToJsonOutputWithDeclaration()
    {
        var r = _sut.JsonToXml("{\"?xml\":{\"@version\":\"1.0\"},\"a\":{\"b\":\"1\"}}", Defaults);
        Assert.True(r.Success, r.Error?.Message);
        Assert.Equal("a", XDocument.Parse(r.Output).Root!.Name.LocalName);
    }

    [Theory]
    [InlineData("<a/>", ConvertDirection.JsonToXml)]
    [InlineData("{}", ConvertDirection.XmlToJson)]
    public void Convert_DirectionMismatch_GivesHint(string input, ConvertDirection direction)
    {
        var r = _sut.Convert(input, direction, Defaults);
        Assert.False(r.Success);
        Assert.Contains("변환 방향", r.Error!.Message);
    }

    [Fact]
    public void Convert_Empty_Fails() => Assert.False(_sut.Convert("  ", ConvertDirection.Auto, Defaults).Success);

    [Fact]
    public void Convert_Unknown_Fails() => Assert.False(_sut.Convert("abc", ConvertDirection.Auto, Defaults).Success);

    [Fact]
    public void BeautifyAndMinify_Json()
    {
        var pretty = _sut.Beautify("{\"a\":[1,2]}");
        Assert.True(pretty.Success);
        Assert.Contains("\n", pretty.Output);

        var mini = _sut.Minify(pretty.Output);
        Assert.Equal("{\"a\":[1,2]}", mini.Output);
    }

    [Fact]
    public void BeautifyAndMinify_Xml_KeepsDeclaration()
    {
        var pretty = _sut.Beautify("<?xml version=\"1.0\" encoding=\"utf-8\"?><a><b>1</b></a>");
        Assert.True(pretty.Success, pretty.Error?.Message);
        Assert.Equal("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<a>\n  <b>1</b>\n</a>", pretty.Output);

        var mini = _sut.Minify(pretty.Output);
        Assert.Equal("<?xml version=\"1.0\" encoding=\"utf-8\"?><a><b>1</b></a>", mini.Output);
    }

    [Fact]
    public void Beautify_Invalid_ReturnsErrorAndOriginal()
    {
        var r = _sut.Beautify("{\"a\":");
        Assert.False(r.Success);
        Assert.Equal("{\"a\":", r.Output);
        Assert.NotNull(r.Error);
    }
}
