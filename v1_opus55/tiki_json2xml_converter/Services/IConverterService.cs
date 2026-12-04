using tiki_json2xml_converter.Models;

namespace tiki_json2xml_converter.Services;

public interface IConverterService
{
    /// <summary>원문을 방향에 따라 변환한다. 예외를 던지지 않고 결과 객체로 돌려준다.</summary>
    ConvertResult Convert(string source, ConvertDirection dir, ConvertOptions opt);

    /// <summary>원문 종류(dir 의 원문)에 맞게 보기 좋게 정렬한다. 파싱 실패 시 <see cref="SourceFormatException"/>.</summary>
    string Pretty(string text, ConvertDirection dir);

    /// <summary>원문 종류(dir 의 원문)에 맞게 압축한다. 파싱 실패 시 <see cref="SourceFormatException"/>.</summary>
    string Minify(string text, ConvertDirection dir);
}

/// <summary>Pretty/Minify 에서 원문 파싱에 실패했을 때 줄/열 정보와 함께 던지는 예외.</summary>
public class SourceFormatException(string message, int? line, int? column, Exception? inner = null)
    : Exception(message, inner)
{
    public int? Line { get; } = line;
    public int? Column { get; } = column;
}
