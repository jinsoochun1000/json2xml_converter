using tiki_json2xml_converter.Models;
using Newtonsoft.Json;

namespace tiki_json2xml_converter.Services;

public interface ISettingsService
{
    /// <summary>"light" 또는 "dark".</summary>
    string Theme { get; set; }

    /// <summary>원문 내용으로 JSON/XML 을 자동 감지해 변환 방향을 바꿀지 여부 (기본 ON).</summary>
    bool AutoDetect { get; set; }

    /// <summary>마지막으로 사용한 변환 옵션 (새 변환의 기본값). 항상 복사본을 돌려준다.</summary>
    ConvertOptions LoadOptions();
    void SaveOptions(ConvertOptions options);

    event Action? Changed;
}

/// <summary>MAUI Preferences 기반 설정 저장소.</summary>
public class SettingsService(IPreferences preferences) : ISettingsService
{
    private const string ThemeKey = "ui.theme";
    private const string OptionsKey = "convert.options";
    private const string AutoDetectKey = "convert.autoDetect";

    public event Action? Changed;

    public string Theme
    {
        get => preferences.Get(ThemeKey, "light") == "dark" ? "dark" : "light";
        set
        {
            preferences.Set(ThemeKey, value == "dark" ? "dark" : "light");
            Changed?.Invoke();
        }
    }

    public bool AutoDetect
    {
        get => preferences.Get(AutoDetectKey, true);
        set
        {
            preferences.Set(AutoDetectKey, value);
            Changed?.Invoke();
        }
    }

    public ConvertOptions LoadOptions() => OptionsSerializer.Deserialize(preferences.Get(OptionsKey, "{}"));

    public void SaveOptions(ConvertOptions options)
    {
        preferences.Set(OptionsKey, OptionsSerializer.Serialize(options));
        Changed?.Invoke();
    }
}

/// <summary>ConvertOptions ↔ JSON (Preferences, ConvertHistory.OptionsJson 공용).</summary>
public static class OptionsSerializer
{
    public static string Serialize(ConvertOptions options) =>
        JsonConvert.SerializeObject(options, Formatting.None);

    public static ConvertOptions Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new ConvertOptions();
        try
        {
            return (JsonConvert.DeserializeObject<ConvertOptions>(json) ?? new ConvertOptions()).Normalize();
        }
        catch (JsonException)
        {
            return new ConvertOptions();
        }
    }
}
