namespace tiki_json2xml_converter.Services;

public enum ToastKind { Success, Info, Warning, Error }

public sealed record ToastMessage(Guid Id, string Text, ToastKind Kind);

/// <summary>우측 하단 토스트. 3초 뒤 자동으로 사라지며 오류 토스트에만 닫기 버튼이 있다.</summary>
public class ToastService
{
    public const int DurationMs = 3000;
    private readonly List<ToastMessage> _items = [];

    public IReadOnlyList<ToastMessage> Items => _items;
    public event Action? Changed;

    public void Success(string text) => Show(text, ToastKind.Success);
    public void Info(string text) => Show(text, ToastKind.Info);
    public void Warning(string text) => Show(text, ToastKind.Warning);
    public void Error(string text) => Show(text, ToastKind.Error);

    public void Show(string text, ToastKind kind)
    {
        var msg = new ToastMessage(Guid.NewGuid(), text, kind);
        _items.Add(msg);
        if (_items.Count > 5) _items.RemoveAt(0);
        Changed?.Invoke();
        _ = RemoveLaterAsync(msg.Id);
    }

    public void Dismiss(Guid id)
    {
        if (_items.RemoveAll(x => x.Id == id) > 0) Changed?.Invoke();
    }

    private async Task RemoveLaterAsync(Guid id)
    {
        await Task.Delay(DurationMs);
        Dismiss(id);
    }
}
