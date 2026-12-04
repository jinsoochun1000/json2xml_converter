// JS interop 최소화: 테마 적용, 원문 편집기 키 처리(Tab → 공백 2칸, Ctrl+Enter → 변환)
window.j2x = {
    setTheme: function (theme) {
        var t = theme === 'dark' ? 'dark' : 'light';
        document.documentElement.setAttribute('data-theme', t);
        document.documentElement.setAttribute('data-bs-theme', t);
    },

    registerEditor: function (el, dotnetRef) {
        if (!el) return;
        el._j2xRef = dotnetRef;
        if (el._j2xRegistered) return;
        el._j2xRegistered = true;
        el.addEventListener('keydown', function (e) {
            if (e.key === 'Tab' && !e.shiftKey && !e.ctrlKey && !e.altKey && !e.metaKey) {
                e.preventDefault();
                if (el.readOnly) return;
                el.setRangeText('  ', el.selectionStart, el.selectionEnd, 'end');
                el.dispatchEvent(new Event('input', { bubbles: true }));
            } else if (e.key === 'Enter' && (e.ctrlKey || e.metaKey)) {
                e.preventDefault();
                if (el._j2xRef) el._j2xRef.invokeMethodAsync('OnConvertShortcut');
            }
        });
    },

    unregisterEditor: function (el) {
        if (el) el._j2xRef = null;
    }
};
