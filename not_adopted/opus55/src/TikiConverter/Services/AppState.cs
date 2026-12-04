namespace TikiConverter.Services;

public enum AppStatus
{
    Ready,
    Converted,
    Saved,
    Loaded,
    Error,
}

/// <summary>
/// 레이아웃(헤더/드로어/상태바)과 페이지가 공유하는 UI 상태.
/// 레이아웃의 버튼은 이벤트로 페이지에 요청을 보내고, 페이지는 상태바 표시를 갱신한다.
/// </summary>
public sealed class AppState
{
    private const string ThemePreferenceKey = "tiki.theme";

    public AppState()
    {
        IsDarkMode = Preferences.Default.Get(ThemePreferenceKey, "light") == "dark";
    }

    public bool IsDarkMode { get; private set; }
    public AppStatus Status { get; private set; } = AppStatus.Ready;
    public string StatusText { get; private set; } = "준비됨";

    /// <summary>테마·상태바 등 레이아웃이 다시 그려야 할 때.</summary>
    public event Action? Changed;

    /// <summary>홈(초기화) / 새 변환 작업 요청.</summary>
    public event Action? ResetRequested;

    /// <summary>변환 내역(목록) 열기 요청.</summary>
    public event Action? HistoryRequested;

    public void ToggleTheme()
    {
        IsDarkMode = !IsDarkMode;
        Preferences.Default.Set(ThemePreferenceKey, IsDarkMode ? "dark" : "light");
        Changed?.Invoke();
    }

    public void SetStatus(AppStatus status, string? text = null)
    {
        Status = status;
        StatusText = text ?? status switch
        {
            AppStatus.Converted => "변환 완료",
            AppStatus.Saved => "저장됨",
            AppStatus.Loaded => "불러옴",
            AppStatus.Error => "오류",
            _ => "준비됨",
        };
        Changed?.Invoke();
    }

    public void RequestReset() => ResetRequested?.Invoke();

    public void RequestHistory() => HistoryRequested?.Invoke();
}
