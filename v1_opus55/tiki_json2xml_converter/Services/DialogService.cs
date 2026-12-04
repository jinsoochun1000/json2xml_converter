namespace tiki_json2xml_converter.Services;

public sealed record ConfirmRequest(string Title, string Message, string ConfirmText, string CancelText, bool Danger);

/// <summary>MainLayout 의 ConfirmDialog 하나를 비동기로 띄우는 서비스.</summary>
public class DialogService
{
    private TaskCompletionSource<bool>? _tcs;

    public ConfirmRequest? Current { get; private set; }
    public event Action? Changed;

    public Task<bool> ConfirmAsync(string title, string message,
        string confirmText = "확인", string cancelText = "취소", bool danger = false)
    {
        _tcs?.TrySetResult(false);
        _tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Current = new ConfirmRequest(title, message, confirmText, cancelText, danger);
        Changed?.Invoke();
        return _tcs.Task;
    }

    public void Close(bool result)
    {
        var tcs = _tcs;
        _tcs = null;
        Current = null;
        Changed?.Invoke();
        tcs?.TrySetResult(result);
    }
}
