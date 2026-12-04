// 코드 에디터 보조 스크립트 (ES module)
// - 줄번호 거터 스크롤 동기화
// - Tab / Shift+Tab 들여쓰기
// - 특정 줄/열로 커서 이동 (오류 위치 이동)

const INDENT = "  ";

export function attach(textarea, gutter) {
    if (!textarea || textarea.__tikiAttached) return;
    textarea.__tikiAttached = true;

    const sync = () => { if (gutter) gutter.scrollTop = textarea.scrollTop; };
    textarea.addEventListener("scroll", sync, { passive: true });

    textarea.addEventListener("keydown", (e) => {
        if (e.key !== "Tab" || textarea.readOnly || e.ctrlKey || e.altKey || e.metaKey) return;
        e.preventDefault();

        const { selectionStart: start, selectionEnd: end, value } = textarea;
        const lineStart = value.lastIndexOf("\n", start - 1) + 1;

        if (!e.shiftKey && start === end) {
            // 커서 위치에 공백 2칸 삽입
            textarea.setRangeText(INDENT, start, end, "end");
        } else {
            // 선택한 줄들 전체 들여쓰기 / 내어쓰기
            const block = value.slice(lineStart, end);
            const lines = block.split("\n");
            const changed = e.shiftKey
                ? lines.map(l => l.startsWith(INDENT) ? l.slice(INDENT.length) : l.replace(/^ /, ""))
                : lines.map(l => INDENT + l);
            const replaced = changed.join("\n");
            textarea.setRangeText(replaced, lineStart, end, "select");
        }
        textarea.dispatchEvent(new Event("input", { bubbles: true }));
    });
}

export function goTo(textarea, line, column) {
    if (!textarea) return;
    const lines = textarea.value.split("\n");
    const targetLine = Math.max(1, Math.min(line || 1, lines.length));
    let offset = 0;
    for (let i = 0; i < targetLine - 1; i++) offset += lines[i].length + 1;
    const col = Math.max(1, Math.min(column || 1, lines[targetLine - 1].length + 1));
    const pos = offset + col - 1;

    textarea.focus();
    textarea.setSelectionRange(pos, Math.min(pos + 1, textarea.value.length));

    // 해당 줄이 화면 가운데 오도록 스크롤
    const lineHeight = parseFloat(getComputedStyle(textarea).lineHeight) || 20;
    textarea.scrollTop = Math.max(0, (targetLine - 1) * lineHeight - textarea.clientHeight / 2);
    textarea.dispatchEvent(new Event("scroll"));
}

// 전역 단축키: Ctrl/Cmd + Enter(변환), S(저장), O(불러오기)
let shortcutHandler = null;

export function registerShortcuts(dotnetRef) {
    unregisterShortcuts();
    shortcutHandler = (e) => {
        if (!(e.ctrlKey || e.metaKey) || e.altKey) return;
        const map = { "Enter": "convert", "s": "save", "S": "save", "o": "open", "O": "open" };
        const action = map[e.key];
        if (!action) return;
        e.preventDefault();
        dotnetRef.invokeMethodAsync("OnShortcut", action);
    };
    window.addEventListener("keydown", shortcutHandler);
}

export function unregisterShortcuts() {
    if (shortcutHandler) window.removeEventListener("keydown", shortcutHandler);
    shortcutHandler = null;
}

export function scrollTop(textarea) {
    if (!textarea) return;
    textarea.scrollTop = 0;
    textarea.scrollLeft = 0;
    textarea.dispatchEvent(new Event("scroll"));
}
