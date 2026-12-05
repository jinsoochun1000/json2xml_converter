# JSON2XML Converter — 개발자 가이드

![JSON2XML Converter 스크린샷](v1_opus55/doc/screenshot/스크린샷%202026-12-04%20213009.png)

JSON ↔ XML 양방향 변환 데스크톱 앱입니다. **.NET MAUI Blazor Hybrid**로 만들었고, 변환 작업을 로컬 SQLite에 저장해 다시 열고 편집할 수 있습니다.

- 1차 타깃: **Windows (WinUI)**
- Android: 빌드가 깨지지 않게만 유지합니다.
- iOS / Mac Catalyst: 템플릿 설정만 남아 있고 빌드는 확인하지 않았습니다(Mac 필요).

---

## 1. 빠른 시작

### 1.1 준비물

| 항목 | 내용 |
|---|---|
| .NET SDK | 10 이상 (현재 개발 PC는 SDK 11.0.100, 프로젝트 TFM은 `net10.0`) |
| 워크로드 | `dotnet workload install maui` (Windows만 개발한다면 `maui-windows`) |
| IDE | Visual Studio 2026 (.NET MAUI 워크로드) 또는 VS Code + C# Dev Kit |
| 런타임 | Windows 10 1809(17763) 이상, WebView2 런타임 |

### 1.2 빌드·실행

```powershell
# 앱: 반드시 앱 프로젝트 폴더에서 TFM을 지정해 빌드합니다
cd v1_opus55/tiki_json2xml_converter
dotnet build -f net10.0-windows10.0.19041.0

# 단위 테스트: v1_opus55 폴더에서
cd v1_opus55
dotnet test tiki_json2xml_converter.Tests
```

- **실행과 디버그는 Visual Studio에서 합니다.** `tiki_json2xml_converter.slnx`를 열고, 시작 프로젝트는 `tiki_json2xml_converter`, 실행 대상은 `Windows Machine`으로 지정합니다.
  - Windows 앱은 **MSIX 패키지 앱**(`WindowsPackageType=MSIX`)이라서 `dotnet run`이나 `bin\...\*.exe` 직접 실행으로는 띄울 수 없습니다.
  - F5를 누르면 VS가 패키지를 등록한 뒤 실행합니다. 이때 Windows **개발자 모드**가 켜져 있어야 합니다(설정 > 시스템 > 개발자용).
- **주의:** 루트에서 `dotnet build -f net10.0-windows10.0.19041.0`처럼 솔루션 전체에 TFM을 지정하면 실패합니다. 테스트 프로젝트(`net10.0`)에는 그 TFM이 없기 때문입니다.
- **디버그 빌드**에서는 BlazorWebView 개발자 도구가 켜집니다. 앱 창에서 `F12`(또는 `Ctrl+Shift+I`)로 DevTools를 열 수 있습니다.

### 1.3 게시 (Windows MSIX)

이 앱은 **Microsoft Store 앱과 연결**되어 있습니다(`Package.StoreAssociation.xml`).
- 매니페스트의 패키지 ID(`FA4C9868.TIKIJSON2XMLConverter`), 게시자(`CN=C105232A-…`), 게시자 표시 이름은 Store 계정에서 받은 값입니다.
- 이 값들은 직접 고치지 말고, VS의 **게시 > 스토어와 앱 연결**로 다시 연결해 바꿉니다.
- `Package.StoreAssociation.xml`은 `.gitignore` 대상이라 저장소에 올라가지 않습니다. 다른 PC에서 게시하려면 그 PC에서 Store와 다시 연결해야 합니다.

**게시 방법**
- **Visual Studio:** 솔루션 탐색기에서 프로젝트를 우클릭하고 **게시**를 선택합니다. 배포 방법은 **Microsoft Store**를 고릅니다.
  - Store에 올릴 업로드 파일(`.msixupload`)과 테스트용 `.msix`가 함께 만들어집니다.
  - 버전은 마법사에서 지정하며 `Package.appxmanifest`의 `Version`에 기록됩니다. 예: `1.1.2.0`
- **CLI:** 확인용 빌드만 가능합니다. Store 업로드 파일(`.msixupload`)은 만들어지지 않습니다. 아래 두 가지에 주의하세요.
  - `-r win-x64`는 쓰지 마세요. 여러 플랫폼을 함께 대상으로 하는 프로젝트라 복원 단계에서 NU1102 오류가 납니다.
  - dotnet SDK에는 기호 변환 도구(`mspdbcmf.exe`)가 없어서 `-p:AppxSymbolPackageEnabled=false`가 필요합니다.

  ```powershell
  cd v1_opus55/tiki_json2xml_converter
  dotnet publish -f net10.0-windows10.0.19041.0 -c Release -p:RuntimeIdentifierOverride=win-x64 -p:AppxSymbolPackageEnabled=false
  ```

**결과물과 서명**
- **결과물:** `AppPackages\tiki_json2xml_converter_{버전}_Test\` 폴더에 생깁니다.
  - 앱 패키지: `tiki_json2xml_converter_{버전}_x64.msix`
  - 의존 패키지: `Dependencies\x64\Microsoft.WindowsAppRuntime.*.msix`
- **서명:**
  - Store 업로드 패키지는 서명하지 않습니다(`AppxPackageSigningEnabled=False`). Store가 서명합니다.
  - 테스트용 `.msix`는 VS가 만든 임시 Store 인증서로 서명합니다(`GenerateTemporaryStoreCertificate`). 인증서 주체가 매니페스트의 게시자와 같아야 하므로, **csproj에 다른 인증서 지문(`PackageCertificateThumbprint`)을 넣지 마세요.** 넣으면 SignTool 오류가 납니다.
- **테스트용 `.msix`를 직접 설치하려면:** 같은 폴더의 `.cer`를 "로컬 컴퓨터 > 신뢰할 수 있는 사람"에 먼저 설치해야 합니다(관리자 권한 필요).
- **비패키지(폴더 복사형)로 되돌리려면:** csproj의 `WindowsPackageType`을 `None`으로, `Properties/launchSettings.json`의 `commandName`을 `Project`로 바꿉니다. 비패키지 앱은 VS 게시 메뉴를 쓸 수 없고 CLI(`-p:WindowsPackageType=None`)로만 게시합니다.

---

## 2. 기술 스택

| 영역 | 사용 기술 | 버전 |
|---|---|---|
| 앱 프레임워크 | .NET MAUI + BlazorWebView (Razor 컴포넌트) | MAUI 10.0.x (`$(MauiVersion)`) |
| 변환 엔진 | Newtonsoft.Json (`XmlNodeConverter`), System.Xml, System.Text.Json(엄격 검증) | Newtonsoft 13.0.4 |
| 로컬 DB | EF Core + SQLite (`EnsureCreated`) | Microsoft.EntityFrameworkCore.Sqlite 10.0.15 |
| 파일 저장 | CommunityToolkit.Maui `FileSaver` | **16.0.0 고정** (17.x는 net11 전용) |
| 파일 열기 | MAUI `FilePicker` | — |
| 설정 | MAUI `Preferences` | — |
| UI | Bootstrap 5.3.3, Bootstrap Icons 1.11.3 (**wwwroot에 로컬 포함, CDN 사용 금지**) | — |
| 테스트 | xUnit 2.9.3 | — |

---

## 3. 폴더 구조

```
v1_opus55/
 ├─ tiki_json2xml_converter.slnx     솔루션 (앱 + 테스트)
 ├─ prompt.md                        (비어 있음)
 ├─ doc/                             작업 지시/결과 기록
 │   ├─ prompt_YYMMDD_HHMM.md         받은 지시 원문 (최초 명세: prompt_261203_1354.md)
 │   ├─ result_YYMMDD_HHMM.md         변경 파일, 판단 근거, 남은 이슈
 │   └─ screenshot/                   화면 캡처
 ├─ tiki_json2xml_converter/         MAUI Blazor Hybrid 앱
 │   ├─ MauiProgram.cs                DI 등록, DB 생성
 │   ├─ App.xaml(.cs), MainPage.xaml  창 생성 → BlazorWebView 호스트
 │   ├─ Components/
 │   │   ├─ Routes.razor               라우터 (기본 레이아웃 MainLayout)
 │   │   ├─ Layout/   MainLayout       헤더(햄버거·다크모드·홈) + 본문 + 상태바
 │   │   │            NavMenu          햄버거 패널: 목록 / 새 변환 / 설정(다크 모드, 기본 옵션)
 │   │   │            StatusBar        모드·글자 수·줄 수·ms·DB명·상태 배지
 │   │   ├─ Pages/    ConvertList      "/"               목록·검색·방향 필터·삭제
 │   │   │            ConvertEdit      "/convert", "/convert/{Id:int}"  변환 편집 화면
 │   │   │            NotFound         "/not-found"
 │   │   └─ Shared/   CodePane         원문/결과 편집 영역(섹션 제목 + textarea)
 │   │                ConvertToolbar   방향 세그먼트, 자동 감지, 변환, 정렬/압축/복사/지우기, 옵션, EndContent 슬롯
 │   │                OptionsEditor    변환 옵션 폼 (툴바 드롭다운·설정 메뉴 공용)
 │   │                Toast, ConfirmDialog
 │   ├─ Models/       ConvertDirection(+확장 메서드), ConvertOptions, ConvertResult, ConvertHistory
 │   ├─ Services/     ConverterService     변환 엔진 (MAUI 의존성 없음)
 │   │                FileHelpers          인코딩 판별·방향 감지·파일명 (순수 함수)
 │   │                FileService          FilePicker / FileSaver
 │   │                HistoryRepository    EF Core 저장소
 │   │                SettingsService      Preferences (+ OptionsSerializer)
 │   │                ToastService, DialogService, EditorState
 │   ├─ Data/         AppDbContext
 │   ├─ Platforms/    플랫폼별 진입점·매니페스트
 │   ├─ Resources/    AppIcon(appicon.svg 배경 + appiconfg.png 로고), Splash(splash.png), Fonts, Images, Raw
 │   └─ wwwroot/      index.html, css/app.css(테마 변수), js/app.js(JS interop), lib/(bootstrap, bootstrap-icons)
 └─ tiki_json2xml_converter.Tests/   xUnit (앱 소스를 링크로 포함)
     ├─ ConverterServiceTests.cs
     └─ FileHelpersTests.cs
```

---

## 4. 아키텍처

### 4.1 계층과 원칙

```
Razor 페이지/컴포넌트 (UI 로직만)
        │  @inject
        ▼
Services ── ConverterService (순수 .NET) ── Newtonsoft / System.Xml
         ├─ HistoryRepository ── IDbContextFactory<AppDbContext> ── SQLite
         ├─ FileService ── FilePicker / FileSaver (+ FileHelpers)
         └─ SettingsService ── Preferences
```

- **페이지에는 UI 로직만 둡니다.** 변환·파일·DB 로직은 모두 서비스에 있습니다.
- **`ConverterService`와 `FileHelpers`는 MAUI에 의존하지 않습니다.** 그래서 일반 `net10.0` 테스트 프로젝트에서 소스 링크로 바로 테스트할 수 있습니다. 이 두 파일에 MAUI API(`FileSystem`, `Preferences` 등)를 쓰지 마세요.
- **`ConverterService.Convert`는 예외를 던지지 않습니다.** 실패하면 `ConvertResult.Fail(error, line, column, ms)`를 돌려줍니다.
- 반대로 **`Pretty`/`Minify`는 실패 시 `SourceFormatException`(줄/열 포함)을 던집니다.** 화면에서 이 예외를 잡아 같은 오류 박스로 보여줍니다.

### 4.2 DI 수명 (`MauiProgram.cs`)

| 수명 | 서비스 | 이유 |
|---|---|---|
| Singleton | `IConverterService`, `IHistoryRepository`, `IFileService`, `IFileSaver`, `IPreferences`, `ISettingsService` | 상태가 없습니다. 저장소는 호출마다 `IDbContextFactory`로 DbContext를 새로 만들기 때문에 Singleton으로 등록해도 안전합니다. |
| Scoped | `ToastService`, `DialogService`, `EditorState` | BlazorWebView 단위의 UI 상태입니다. |

### 4.3 컴포넌트 간 통신

- **`EditorState`**: 변환 화면이 상태(모드, 글자/줄 수, 결과 길이, ms, 정상/오류/변경됨)를 `Update()`로 올립니다. `StatusBar`는 `Changed` 이벤트를 구독해 다시 그립니다. 목록 화면은 `SetList()`를 씁니다.
- **`ToastService` / `DialogService`**: 페이지에서 호출하고, 레이아웃에 놓인 `Toast` / `ConfirmDialog`가 표시합니다. `DialogService`는 `Task<bool>`로 결과를 돌려줍니다.
- **`ISettingsService.Changed`**: 테마·자동 감지·옵션이 바뀌면 레이아웃과 메뉴가 갱신됩니다.

### 4.4 JS interop (최소화 원칙)

`wwwroot/js/app.js`의 `window.j2x`가 하는 일은 아래뿐입니다.

| 함수 | 용도 |
|---|---|
| `setTheme(theme)` | `<html data-theme / data-bs-theme>` 전환 |
| `registerEditor(el, dotnetRef)` | 원문 textarea에서 `Tab` → 공백 2칸, `Ctrl+Enter` → `[JSInvokable] OnConvertShortcut` 호출 |
| `unregisterEditor(el)` | 해제 |

클립보드는 MAUI `Clipboard.Default`를 쓰므로 JS가 필요 없습니다. JS 기능을 추가할 때도 이 파일 하나에 모아 주세요.

---

## 5. 핵심 흐름

### 5.1 변환 (`ConvertEdit.ConvertClickAsync`)

1. 원문이 비어 있으면 "원문을 입력하세요" 토스트를 띄우고 중단합니다.
2. `Task.Run(() => Converter.Convert(src, dir, opt))`로 UI 스레드 밖에서 변환합니다. 진행 중에는 버튼에 스피너를 보이고 비활성화합니다.
3. 성공하면 결과를 표시하고 상태를 "정상"으로 바꿉니다. 실패하면 결과를 비우고, 빨간 오류 박스에 `ConvertResult.PositionText`(`줄 n, 열 m`)와 메시지를 보여줍니다.

### 5.2 변환 규칙 (`Services/ConverterService.cs`)

**JSON → XML**
- 최상위가 속성 1개짜리 객체면 그 속성명을 루트로 씁니다. 그 외에는 `RootElementName`(기본 `root`)으로 감쌉니다. 최상위 배열은 `{ "item": [...] }`로 감싼 뒤 변환합니다.
- 값이 배열이거나 키가 `@`, `#`, `$`, `?`로 시작하는 단일 속성은 루트로 쓸 수 없으므로 감쌉니다. JSON의 `?xml` 키는 제거합니다(선언은 옵션으로 제어).
- `@name` → 속성, `#text` → 텍스트, `#cdata-section` → CDATA (Newtonsoft 규칙)
- XML 이름에 쓸 수 없는 키는 Newtonsoft가 `XmlConvert.EncodeName`을 적용합니다(`1st` → `_x0031_st`). **직접 한 번 더 인코딩하면 이중 인코딩되니 하지 마세요.**
- 후행 콤마·주석 검출: Newtonsoft는 `{ "a": 1, }`를 허용합니다. 그래서 Newtonsoft로 파싱한 뒤 `System.Text.Json`으로 한 번 더 엄격하게 검증합니다(`ValidateStrictJson`). STJ가 주는 바이트 위치는 문자 열 번호로 바꿉니다.
- 날짜와 소수 자릿수를 보존하려고 `DateParseHandling.None`, `FloatParseHandling.Decimal`을 씁니다.

**XML → JSON**
- XXE를 막으려고 `DtdProcessing = Prohibit`, `XmlResolver = null`을 씁니다(`CreateSecureReaderSettings`). DTD가 있으면 거부합니다.
- XML 선언 노드는 결과에서 제외합니다.
- `InferValueTypes` 옵션: `"true"`/`"false"` → bool, 숫자 문자열 → number로 바꿉니다. 앞자리 0(`"007"`)이나 15자리를 넘는 숫자는 문자열로 둡니다. 속성값(`@isbn`)도 대상입니다.

**공통**
- 결과 줄바꿈은 LF(`\n`)로 통일합니다(`NormalizeNewLines`).
- Pretty/Minify는 원문 종류에 맞게 동작합니다(JSON: `JToken`, XML: `XDocument`).

### 5.3 방향 자동 감지

- `FileHelpers.DetectByContent`는 공백·BOM을 뺀 첫 글자로 판별합니다. `{`, `[` → JSON, `<` → XML, 그 외 → 판별 불가(`null`)입니다.
- 감지 결과가 **바뀔 때만** 방향을 전환합니다. 사용자가 직접 고른 방향을 입력할 때마다 덮어쓰지 않기 위해서입니다.
- 파일 불러오기는 확장자를 우선합니다(`DetectDirection`: `.json`, `.xml`). `.txt`일 때만 내용으로 판별합니다.
- 켜고 끄는 곳은 툴바의 `자동 감지` 토글뿐입니다. 상태는 Preferences `convert.autoDetect`에 저장합니다(기본 ON).

### 5.4 저장 (`ConvertEdit.SaveAsync`)

- 검증: 제목은 필수이고 200자 이하입니다. 위반하면 입력란 아래 메시지를 띄우고 포커스를 옮깁니다.
- 결과가 비었거나 "변경됨" 상태면 저장 직전에 자동으로 변환합니다. 변환이 실패하면 저장을 중단합니다.
- `HistoryRepository.UpsertAsync`: `Id`가 0이거나 없는 레코드면 Insert, 있으면 Update입니다. 신규 저장 뒤에는 URL을 `/convert/{newId}`로 교체합니다.
- 저장하지 않은 변경이 있을 때 앱 안에서 이동하면 `NavigationLock.OnBeforeInternalNavigation`이 확인 다이얼로그를 띄웁니다. 창 닫기에는 적용되지 않습니다.

### 5.5 파일 입출력

- **열기 (`FileService.OpenAsync`)**
  - 허용 형식: `.json`, `.xml`, `.txt` (플랫폼별 형식은 `SupportedTypes` 참고)
  - 10MB를 넘으면 `confirmLargeFile` 콜백으로 진행 여부를 묻습니다.
  - 인코딩 판별(`FileHelpers.DecodeText`)은 BOM(UTF-8/UTF-16 LE·BE) → BOM 없는 UTF-16 패턴 → 엄격한 UTF-8 → CP949 순서로 시도합니다.
- **내보내기 (`FileService.SaveAsync`)**
  - UTF-8(BOM 없음)으로 저장합니다.
  - 기본 파일명은 `{제목 또는 converted}_yyyyMMdd_HHmmss.{xml|json}`이고, 파일명에 쓸 수 없는 문자는 `_`로 바꿉니다.
  - 사용자가 취소하면 `null`을 돌려주고, 화면에는 아무 메시지도 띄우지 않습니다.

---

## 6. 데이터와 설정

### 6.1 SQLite

- 경로: `FileSystem.AppDataDirectory/converter.db`
  - Windows(MSIX 패키지 앱): `%LOCALAPPDATA%\Packages\FA4C9868.TIKIJSON2XMLConverter_{게시자 해시}\LocalState\converter.db`. 앱을 제거하면 이 폴더도 함께 지워집니다.
  - 앱 시작 시 `EnsureCreated()`로 생성합니다.
- 테이블 `ConvertHistory`:

| 컬럼 | 타입 | 비고 |
|---|---|---|
| `Id` | int PK | |
| `Title` | string | 필수, 200자 |
| `Tags` | string? | 콤마 구분, 200자 |
| `Direction` | int | `1` = JsonToXml, `2` = XmlToJson |
| `SourceText`, `ResultText` | string | **목록 조회에서는 가져오지 않습니다**(Select 프로젝션) |
| `OptionsJson` | string | `ConvertOptions` 직렬화 |
| `CreatedAt`, `UpdatedAt` | DateTime | 로컬 시간(`DateTime.Now`) |

- 인덱스: `IX_ConvertHistory_UpdatedAt_Desc`, `IX_ConvertHistory_Title`
- 검색은 `LIKE`로 제목과 태그를 찾습니다. `%`, `_`, `\`는 이스케이프합니다.

> **스키마를 바꿀 때:** `EnsureCreated`는 이미 있는 DB를 갱신하지 않습니다. 컬럼을 추가하거나 바꾸려면 EF Core 마이그레이션(`Migrate()`)으로 전환해야 합니다. 개발 중에는 DB 파일을 지우고 다시 실행하는 방법도 있습니다.

### 6.2 Preferences 키

| 키 | 값 | 기본값 |
|---|---|---|
| `ui.theme` | `light` / `dark` | `light` |
| `convert.autoDetect` | bool | `true` |
| `convert.options` | `ConvertOptions` JSON | `{}` → 모든 속성 기본값 |

- `OptionsSerializer.Deserialize`는 누락된 속성에 기본값을 채우고, 형식이 깨진 JSON이면 새 `ConvertOptions`를 돌려줍니다. 끝에 `Normalize()`로 값을 보정합니다.
- 옵션을 추가해도 예전 레코드와 Preferences를 그대로 읽을 수 있습니다.

---

## 7. UI 규칙

- **테마:** `wwwroot/css/app.css`의 CSS 변수(`--c-primary`, `--c-surface`, `--radius`, `--gap`, `--font-mono` …)로 구현합니다. `<html data-theme="dark">`일 때 변수 값을 덮어씁니다. **색상·간격을 하드코딩하지 말고 변수를 쓰세요.**
- **디자인 값:** 메인 컬러 `#1E6BFF`, 카드 radius 8px, 섹션 간격 16px, 고정폭 폰트 `Consolas, "D2Coding", monospace`
- **반응형:** 창 너비가 900px 미만이면 원문/결과가 상하 배치로 바뀌고 툴바가 줄바꿈됩니다.
- **문구와 툴팁:** 버튼 문구와 메시지는 모두 한국어로 씁니다. 아이콘 버튼에는 `title` 툴팁을 답니다.
- **토스트와 다이얼로그:**
  - 토스트는 우측 하단에 3초 동안 표시합니다. 닫기 버튼은 오류 토스트에만 둡니다.
  - 삭제와 전체 지우기는 반드시 확인 다이얼로그를 거칩니다.
- **변환 화면 배치(현재):**
  1. 제목/태그 입력 카드
  2. 툴바 카드: 방향 세그먼트 · 자동 감지 · **변환** · 정렬/압축/복사/지우기 · 옵션 │ 파일 불러오기 · 파일 내보내기(결과/원문) · 저장 · 목록
  3. 2분할 편집 영역(결과 쪽 섹션 제목 오른쪽에 `복사` 버튼)
  4. 하단 상태바

  툴바 오른쪽 버튼들은 `ConvertToolbar`의 `EndContent` 슬롯으로 페이지에서 넣습니다. 버튼 동작은 페이지에 남겨 둡니다.

---

## 8. 테스트

- 테스트 프로젝트는 일반 `net10.0`이라 MAUI 앱 프로젝트를 직접 참조할 수 없습니다. 그래서 MAUI 의존성이 없는 아래 소스를 `<Compile Include=... Link=...>`로 포함합니다.
  - `Models/ConvertDirection.cs`, `ConvertOptions.cs`, `ConvertResult.cs`
  - `Services/IConverterService.cs`, `ConverterService.cs`, `FileHelpers.cs`
- **새 순수 로직 파일을 테스트하려면** `tiki_json2xml_converter.Tests.csproj`에 링크를 추가하세요. 링크한 파일이 MAUI API를 참조하면 테스트 빌드가 깨집니다.
- 현재 테스트는 **61개이고 모두 통과**합니다(2026-12-03 기준). 다루는 범위는 다음과 같습니다.
  - 명세 샘플 1~5: 주문 JSON, 최상위 배열, book XML + 타입 추론, 잘못된 JSON/XML의 줄·열, DTD 거부
  - 이름 인코딩, `#text`/CDATA, `json:Array`, 왕복 변환, 타입 추론 경계값, Pretty/Minify
  - 인코딩 판별, 파일명 치환, 내용 기반 방향 감지
- UI(저장·목록·파일 대화상자 등)는 자동 테스트가 없습니다. 실행해서 직접 확인하세요. 확인 항목은 `doc/prompt_261203_1354.md` 9장의 샘플 6~7입니다.

---

## 9. 자주 하는 작업

### 변환 옵션 추가하기
1. `Models/ConvertOptions.cs`에 속성과 기본값을 추가합니다. 범위 보정이 필요하면 `Normalize()`도 수정합니다.
2. `Services/ConverterService.cs`의 `JsonToXml` 또는 `XmlToJson`에서 옵션을 반영합니다.
3. `Components/Shared/OptionsEditor.razor`에 입력 UI를 추가합니다. 툴바 드롭다운과 설정 메뉴에 함께 반영됩니다.
4. `ConverterServiceTests.cs`에 테스트를 추가합니다.

DB 스키마는 바꿀 필요가 없습니다. 옵션은 `OptionsJson`에 JSON으로 저장됩니다.

### 페이지 추가하기
- `Components/Pages/`에 `@page "/경로"` 컴포넌트를 만들고, 필요하면 `Layout/NavMenu.razor`에 링크를 추가합니다.
- 서비스는 `@inject`로 받습니다. 로직은 서비스에 두세요.

### 서비스 추가하기
- 인터페이스와 구현을 `Services/`에 만들고, `MauiProgram.cs`에서 수명(상태 없음 → Singleton, UI 상태 → Scoped)에 맞게 등록합니다.

### 아이콘 / 스플래시 교체
- 아이콘 로고는 `Resources/AppIcon/appiconfg.png`(정사각형, 투명 여백)를 교체합니다. 배경색은 `appicon.svg`의 `fill`과 csproj `MauiIcon`의 `Color`로 바꿉니다.
- 스플래시는 `Resources/Splash/splash.png`를 교체합니다.
- 원본은 512px 이상 또는 SVG를 권장합니다. 현재 이미지는 210px이라 큰 아이콘에서 흐릴 수 있습니다.

---

## 10. 작업 기록 규칙 (`doc/`)

작업 하나가 끝날 때마다 아래 두 파일을 남깁니다.

- `doc/prompt_YYMMDD_HHMM.md`: 받은 지시 원문
- `doc/result_YYMMDD_HHMM.md`: 변경 파일, 확인 결과, **모호한 부분에 대한 판단**, 남은 이슈

설계 의도가 궁금할 때는 아래 문서에 근거가 정리되어 있습니다.

- `doc/prompt_261203_1354.md`: 최초 명세
- `doc/result_261203_1354.md`의 "모호한 부분에 대한 판단"

---

## 11. 알려진 제약

- **XML 단일/배열 모호성:** XML → JSON에서 같은 이름 요소가 1개면 객체, 2개 이상이면 배열이 됩니다. 그래서 원소 1개짜리 배열은 왕복 변환에서 배열이 아니게 됩니다. JSON → XML에서 `json:Array` 옵션을 켜면 피할 수 있습니다.
- **오류 메시지:** 세부 원인은 .NET과 Newtonsoft의 영어 메시지를 그대로 씁니다. 줄/열과 오류 분류만 한국어입니다.
- **대용량:** 매 입력마다 textarea 전체 텍스트가 .NET으로 넘어가므로, 수 MB 이상에서는 편집 반응이 느려집니다.
- **자동 감지:** 첫 글자만 봅니다. `123`, `"abc"` 같은 스칼라 JSON은 판별하지 않습니다.
- **네임스페이스 접두사:** 선언되지 않은 접두사(`a:b`) 키는 Newtonsoft 오류가 그대로 표시됩니다.
- **배포 식별값:** `ApplicationId`(Android 등)는 `kr.co.tkinfo.tiki_json2xml_converter`입니다. Windows MSIX의 패키지 ID와 게시자는 Microsoft Store 연결 값(`FA4C9868.TIKIJSON2XMLConverter`, `CN=C105232A-9890-4B76-A942-B3D6909D1FA0`)입니다. 이 값이 바뀌면 앱 데이터 폴더도 바뀌어 기존 DB와 설정이 보이지 않습니다.

---

## 12. 문제 해결

| 증상 | 원인 / 해결 |
|---|---|
| 루트에서 `-f net10.0-windows…` 빌드 실패 | 테스트 프로젝트에 그 TFM이 없습니다. `tiki_json2xml_converter/` 폴더에서 빌드하세요. |
| CommunityToolkit.Maui 업데이트 후 빌드 실패 | 17.x는 net11 전용입니다. 16.0.0을 유지하세요. |
| 테스트 빌드에서 `FileSystem`/`Preferences`를 찾을 수 없음 | 링크된 소스에 MAUI API가 들어갔습니다. MAUI 의존 코드는 다른 서비스로 옮기세요. |
| 컬럼을 추가했는데 DB에 반영되지 않음 | `EnsureCreated`의 한계입니다. DB 파일을 지우거나 마이그레이션으로 전환하세요. |
