using System.Text;
using tiki_json2xml_converter.Models;
using tiki_json2xml_converter.Services;

namespace tiki_json2xml_converter.Tests;

public class FileHelpersTests
{
    [Theory]
    [InlineData("a.json", "", ConvertDirection.JsonToXml)]
    [InlineData("A.XML", "", ConvertDirection.XmlToJson)]
    [InlineData("a.txt", "  {\"a\":1}", ConvertDirection.JsonToXml)]
    [InlineData("a.txt", "\n[1]", ConvertDirection.JsonToXml)]
    [InlineData("a.txt", "<a/>", ConvertDirection.XmlToJson)]
    public void DetectDirection_ByExtensionOrFirstChar(string name, string content, ConvertDirection expected) =>
        Assert.Equal(expected, FileHelpers.DetectDirection(name, content));

    [Theory]
    [InlineData("{\"a\":1}", ConvertDirection.JsonToXml)]
    [InlineData("\r\n\t [1,2]", ConvertDirection.JsonToXml)]
    [InlineData("\uFEFF<?xml version=\"1.0\"?><a/>", ConvertDirection.XmlToJson)]
    [InlineData("   <book/>", ConvertDirection.XmlToJson)]
    public void DetectByContent_JsonOrXml(string content, ConvertDirection expected) =>
        Assert.Equal(expected, FileHelpers.DetectByContent(content));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("hello")]
    [InlineData("123")]
    public void DetectByContent_Unknown_ReturnsNull(string content) =>
        Assert.Null(FileHelpers.DetectByContent(content));

    [Fact]
    public void DetectDirection_Unknown_ReturnsNull() =>
        Assert.Null(FileHelpers.DetectDirection("a.txt", "hello"));

    [Fact]
    public void DecodeText_Utf8WithBom()
    {
        var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes("{\"a\":\"한글\"}")).ToArray();
        var (text, enc) = FileHelpers.DecodeText(bytes);
        Assert.Equal("{\"a\":\"한글\"}", text);
        Assert.Equal("UTF-8 (BOM)", enc);
    }

    [Fact]
    public void DecodeText_Utf16LeWithBom()
    {
        var bytes = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes("<a>한글</a>")).ToArray();
        Assert.Equal("<a>한글</a>", FileHelpers.DecodeText(bytes).Text);
    }

    [Fact]
    public void DecodeText_Utf16LeWithoutBom()
    {
        var bytes = Encoding.Unicode.GetBytes("<root><a>abc</a></root>");
        Assert.Equal("<root><a>abc</a></root>", FileHelpers.DecodeText(bytes).Text);
    }

    [Fact]
    public void DecodeText_Utf8WithoutBom()
    {
        var bytes = Encoding.UTF8.GetBytes("홍길동");
        Assert.Equal(("홍길동", "UTF-8"), FileHelpers.DecodeText(bytes));
    }

    [Fact]
    public void BuildExportFileName_SanitizesAndFormats()
    {
        var name = FileHelpers.BuildExportFileName("주문: A/B?", "xml", new DateTime(2026, 12, 3, 14, 5, 9));
        Assert.Equal("주문_ A_B__20261203_140509.xml", name);
    }

    [Fact]
    public void BuildExportFileName_EmptyTitle_UsesConverted()
    {
        var name = FileHelpers.BuildExportFileName("  ", ".json", new DateTime(2026, 1, 2, 3, 4, 5));
        Assert.Equal("converted_20260102_030405.json", name);
    }
}
