# tiki converter — JSON2XML & XML2JSON Converter

JSON과 XML을 양방향으로 변환하고, 변환 내역을 로컬 SQLite에 저장하는 **.NET MAUI Blazor Hybrid** 앱입니다 (Windows / macOS / Android / iOS).

## 실행

```powershell
# 단위 테스트 (Core: 변환 엔진 + SQLite 저장소)
dotnet test tests/TikiConverter.Core.Tests

# Windows 실행
dotnet build src/TikiConverter -f net11.0-windows10.0.19041.0 -t:Run

# Android 빌드 (에뮬레이터/기기 연결 시 -t:Run)
dotnet build src/TikiConverter -f net11.0-android
```

> 대상 프레임워크는 **net11.0** 입니다 (이 개발 환경에 .NET 11 SDK와 MAUI 11 워크로드만 설치돼 있음).
> .NET 10 에서 빌드하려면 두 `.csproj` 의 `net11.0` 을 `net10.0` 으로 바꾸고, `Microsoft.Extensions.Logging.Debug` 를 10.x 로 내리면 됩니다. 코드는 바꿀 필요가 없습니다.

## 솔루션 구조

```
TikiConverter.slnx
├─ src/
│  ├─ TikiConverter.Core/                 # UI·플랫폼 의존성 없는 순수 로직 (net11.0)
│  │  ├─ Models/
│  │  │  ├─ ConversionModels.cs           # DataFormat, ConvertDirection, ConvertOptions, ConvertResult, ConvertError
│  │  │  └─ ConvertHistory.cs             # [Table("TB_CONVERT_HISTORY")] 엔티티
│  │  ├─ Services/
│  │  │  ├─ IConverterService.cs
│  │  │  └─ ConverterService.cs           # Newtonsoft XmlNodeConverter 기반 변환/포맷팅
│  │  └─ Data/
│  │     ├─ IHistoryRepository.cs
│  │     └─ SqliteHistoryRepository.cs    # sqlite-net-pcl
│  │
│  └─ TikiConverter/                      # MAUI Blazor Hybrid 앱
│     ├─ MauiProgram.cs                   # DI 등록
│     ├─ Services/
│     │  ├─ IFileService.cs               # IFileService, IClipboardService
│     │  ├─ MauiFileService.cs            # FilePicker + CommunityToolkit FileSaver, Clipboard
│     │  ├─ AppState.cs                   # 테마·상태바·레이아웃↔페이지 이벤트
│     │  └─ SampleData.cs
│     ├─ Components/
│     │  ├─ Layout/MainLayout.razor       # 헤더, 햄버거 드로어, 상태 표시줄
│     │  ├─ Pages/Converter.razor         # 메인 화면 (@page "/")
│     │  └─ Shared/
│     │     ├─ CodeEditor.razor           # 줄번호 거터가 있는 textarea 에디터
│     │     ├─ HistoryModal.razor         # 변환 내역 조회/불러오기/삭제
│     │     └─ Icon.razor                 # 인라인 SVG 아이콘
│     └─ wwwroot/
│        ├─ index.html                    # Pretendard / JetBrains Mono 웹폰트
│        ├─ app.css                       # 라이트/다크 디자인 토큰 + 전체 스타일
│        └─ js/editor.js                  # 거터 스크롤 동기화, Tab 들여쓰기, 오류 위치 이동, 단축키
└─ tests/
   └─ TikiConverter.Core.Tests/           # xUnit 41개 (변환 엔진 + 저장소)
```

계층은 **UI(Razor) → IConverterService / IHistoryRepository / IFileService** 로만 의존하며, 모두 `MauiProgram.cs` 에서 DI로 연결됩니다. Core 프로젝트는 MAUI 없이 테스트할 수 있습니다.

## NuGet 패키지

| 프로젝트 | 패키지 | 버전 | 용도 |
|---|---|---|---|
| Core | `Newtonsoft.Json` | 13.0.4 | JSON 파싱, `XmlNodeConverter` |
| Core | `sqlite-net-pcl` | 1.11.285 | SQLite ORM (네이티브 SQLite 번들 포함) |
| App | `CommunityToolkit.Maui` | 17.0.0 | `FileSaver` (플랫폼별 저장 다이얼로그) |
| App | `Microsoft.Maui.Controls`, `Microsoft.AspNetCore.Components.WebView.Maui` | `$(MauiVersion)` | MAUI / BlazorWebView |
| Tests | `xunit`, `Microsoft.NET.Test.Sdk` | 2.9.3 / 17.14.1 | 단위 테스트 |

UI 프레임워크는 MudBlazor 대신 **커스텀 CSS** 를 썼습니다 (요청서에서 허용한 대안). 참고 UI의 색상·간격·2단 카드 레이아웃을 정확히 맞추기 쉽고, 의존성이 하나 줄어듭니다.

## 변환 규칙

**JSON → XML**

| 입력 | 결과 |
|---|---|
| `{"order":{...}}` (키 1개, 값이 객체) | `<order>…</order>` — 키가 루트 (옵션 *항상 루트로 감싸기* 로 강제 래핑 가능) |
| `{"a":1,"b":2}` (키 여러 개) | `<Root><a>1</a><b>2</b></Root>` |
| `[...]` (배열) | `<Root><Item>…</Item><Item>…</Item></Root>` |
| `"text"` / `42` (원시값) | `<Root>text</Root>` |
| `"@id"` / `"#text"` / `"#cdata-section"` | 속성 / 텍스트 노드 / CDATA |
| `"first name"`, `"1st"` 처럼 XML 이름이 될 수 없는 키 | `first_x0020_name`, `_x0031_st` 로 인코딩 (XML → JSON 시 원래 이름으로 복원) |

- 날짜 문자열과 소수(`1.10`)는 원문 그대로 유지합니다 (`DateParseHandling.None`, `FloatParseHandling.Decimal`).
- 중복 키, 최상위 값 뒤의 추가 데이터(`{} {}`)는 오류로 처리합니다.

**XML → JSON**

- 속성은 `@name`, 텍스트는 `#text`, CDATA는 `#cdata-section`, 주석은 `#comment` 로 보존합니다.
- XML 선언(`?xml`)은 결과에서 뺍니다. *루트 생략* 옵션을 켜면 최상위 엘리먼트도 뺍니다.
- DTD는 무시하고 외부 엔티티는 해석하지 않습니다 (XXE 방지).
- XML에는 타입 정보가 없으므로 숫자와 불리언은 문자열로 나옵니다 (`"18000"`). 0으로 시작하는 코드(`"00123"`) 같은 값이 손상되지 않게 하려고 일부러 타입을 추론하지 않습니다.

**오류 표시**: 파서 오류의 Line/Column을 우측 패널 Alert 배너에 보여 주고, **[위치로 이동]** 을 누르면 원본 에디터의 해당 위치로 커서가 이동합니다.

## 저장소 (SQLite)

- 파일 위치: `FileSystem.AppDataDirectory/tiki_converter.db3`
- 테이블 `TB_CONVERT_HISTORY`: `ID, TITLE(≤200), DIRECTION, ROOT_NAME, SOURCE_TEXT, RESULT_TEXT, CREATED_AT, UPDATED_AT` (UTC ticks)
- 목록에서 불러온 작업을 다시 [저장]하면 같은 행을 UPDATE 합니다 (브레드크럼에 "저장된 작업 편집" 표시). 홈 아이콘이나 *새 변환 작업* 을 누르면 다음 저장은 새 행으로 INSERT 됩니다.
- 결과가 없거나 원본이 바뀐 상태에서 저장하면 먼저 자동으로 다시 변환하고, 변환 오류가 있으면 저장하지 않습니다.

## 단축키

`Ctrl/Cmd + Enter` 변환 · `Ctrl/Cmd + S` 저장 · `Ctrl/Cmd + O` 파일 불러오기 · 에디터에서 `Tab` / `Shift+Tab` 들여쓰기·내어쓰기

## 참고

- 웹폰트(Pretendard, JetBrains Mono)는 CDN에서 불러옵니다. 오프라인에서는 맑은 고딕/Apple SD Gothic Neo와 Consolas/Menlo로 대체됩니다. 완전히 오프라인으로 배포하려면 woff2 파일을 `wwwroot/fonts/` 에 넣고 `@font-face` 로 바꾸세요. D2Coding이 설치돼 있으면 코드 폰트로 먼저 사용합니다.
- Android의 `FileSaver` 는 Android 10 이하에서 저장소 권한이 필요할 수 있습니다 (CommunityToolkit 문서 참고).
