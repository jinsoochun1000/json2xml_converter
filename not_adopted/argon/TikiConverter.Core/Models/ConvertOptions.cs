namespace TikiConverter.Core.Models;

/// <summary>
/// 변환 실행 옵션
/// </summary>
public sealed class ConvertOptions
{
    public ConvertDirection Direction { get; set; } = ConvertDirection.Auto;
    public string RootElementName { get; set; } = "Root";
    public bool PrettyPrint { get; set; } = true;
}
