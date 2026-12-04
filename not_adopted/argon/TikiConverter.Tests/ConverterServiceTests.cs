using Newtonsoft.Json.Linq;
using TikiConverter.Core.Models;
using TikiConverter.Core.Services;

namespace TikiConverter.Tests;

public sealed class ConverterServiceTests
{
    private readonly ConverterService _sut = new();

    [Theory]
    [InlineData("{\"a\":1}", DetectedFormat.Json)]
    [InlineData("  [1, 2, 3]", DetectedFormat.Json)]
    [InlineData("\uFEFF<Root><a/></Root>", DetectedFormat.Xml)]
    [InlineData("plain text", DetectedFormat.Unknown)]
    [InlineData("   ", DetectedFormat.Unknown)]
    public void DetectFormat_ReturnsExpectedFormat(string input, DetectedFormat expected)
    {
        var actual = _sut.DetectFormat(input);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Convert_JsonObjectToXml_UsesCustomRootElement()
    {
        var json = """{"orderId":"ORD-1","amount":5000}""";
        var options = new ConvertOptions
        {
            Direction = ConvertDirection.JsonToXml,
            RootElementName = "Order",
            PrettyPrint = true
        };

        var result = _sut.Convert(json, options);

        Assert.True(result.IsSuccess);
        Assert.Equal(DetectedFormat.Xml, result.TargetFormat);
        Assert.Contains("<Order>", result.Output);
        Assert.Contains("<orderId>ORD-1</orderId>", result.Output);
        Assert.Contains("<amount>5000</amount>", result.Output);
    }

    [Fact]
    public void Convert_JsonArrayToXml_WrapsItemsUnderRoot()
    {
        var json = """[{"id":1},{"id":2}]""";
        var options = new ConvertOptions
        {
            Direction = ConvertDirection.Auto,
            RootElementName = "Root"
        };

        var result = _sut.Convert(json, options);

        Assert.True(result.IsSuccess);
        Assert.Contains("<Root>", result.Output);
        Assert.Contains("<Item>", result.Output);
        Assert.Contains("<id>1</id>", result.Output);
        Assert.Contains("<id>2</id>", result.Output);
    }

    [Fact]
    public void Convert_XmlWithAttributesAndText_PreservesAttributesAndTextInJson()
    {
        var xml = """<Customer tier="VIP">김티키</Customer>""";
        var options = new ConvertOptions
        {
            Direction = ConvertDirection.Auto,
            PrettyPrint = true
        };

        var result = _sut.Convert(xml, options);

        Assert.True(result.IsSuccess);
        Assert.Equal(DetectedFormat.Json, result.TargetFormat);

        var parsed = JObject.Parse(result.Output);
        Assert.Equal("VIP", parsed["Customer"]?["@tier"]?.ToString());
        Assert.Equal("김티키", parsed["Customer"]?["#text"]?.ToString());
    }

    [Fact]
    public void Convert_InvalidJson_ReturnsLineAndColumn()
    {
        var invalidJson = "{\n  \"a\": \n}";
        var result = _sut.Convert(invalidJson, new ConvertOptions());

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.ErrorLine);
        Assert.NotNull(result.ErrorColumn);
    }

    [Fact]
    public void Convert_InvalidXml_ReturnsLineAndColumn()
    {
        var invalidXml = "<Root>\n  <Unclosed>\n</Root>";
        var result = _sut.Convert(invalidXml, new ConvertOptions());

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.ErrorLine);
        Assert.NotNull(result.ErrorColumn);
    }

    [Fact]
    public void FormatAndMinify_Json_WorkCorrectly()
    {
        var compact = "{\"a\":1,\"b\":[2,3]}";
        var formatted = _sut.Format(compact);
        Assert.True(formatted.IsSuccess);
        Assert.Contains("\n", formatted.Output);

        var minified = _sut.Minify(formatted.Output);
        Assert.True(minified.IsSuccess);
        Assert.Equal(compact, minified.Output);
    }
}
