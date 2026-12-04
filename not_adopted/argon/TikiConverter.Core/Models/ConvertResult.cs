namespace TikiConverter.Core.Models;

/// <summary>
/// 변환 및 포맷팅 결과 모델
/// </summary>
public sealed class ConvertResult
{
    public bool IsSuccess { get; init; }
    public string Output { get; init; } = string.Empty;
    public DetectedFormat SourceFormat { get; init; }
    public DetectedFormat TargetFormat { get; init; }
    public string? ErrorMessage { get; init; }
    public int? ErrorLine { get; init; }
    public int? ErrorColumn { get; init; }

    public static ConvertResult Success(string output, DetectedFormat sourceFormat, DetectedFormat targetFormat) => new()
    {
        IsSuccess = true,
        Output = output,
        SourceFormat = sourceFormat,
        TargetFormat = targetFormat
    };

    public static ConvertResult Failure(string errorMessage, DetectedFormat sourceFormat = DetectedFormat.Unknown, int? line = null, int? column = null) => new()
    {
        IsSuccess = false,
        ErrorMessage = errorMessage,
        SourceFormat = sourceFormat,
        ErrorLine = line,
        ErrorColumn = column
    };
}
