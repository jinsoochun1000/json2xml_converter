namespace tiki_json2xml_converter.Models;

/// <summary>변환(또는 정렬/압축) 결과. 실패해도 예외 대신 이 값을 돌려준다.</summary>
/// <param name="Success">성공 여부</param>
/// <param name="Output">결과 텍스트 (실패 시 빈 문자열)</param>
/// <param name="Error">오류 메시지</param>
/// <param name="Line">오류 줄 번호 (1부터, 알 수 없으면 null)</param>
/// <param name="Column">오류 열 번호 (1부터, 알 수 없으면 null)</param>
/// <param name="ElapsedMs">소요 시간(ms)</param>
public record ConvertResult(bool Success, string Output, string? Error,
                            int? Line, int? Column, long ElapsedMs)
{
    public static ConvertResult Ok(string output, long elapsedMs) =>
        new(true, output, null, null, null, elapsedMs);

    public static ConvertResult Fail(string error, int? line, int? column, long elapsedMs) =>
        new(false, "", error, line, column, elapsedMs);

    /// <summary>"줄 3, 열 5" 형태의 위치 문자열. 위치가 없으면 null.</summary>
    public string? PositionText =>
        Line is > 0 ? (Column is > 0 ? $"줄 {Line}, 열 {Column}" : $"줄 {Line}") : null;
}
