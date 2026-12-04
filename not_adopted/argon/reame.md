# tiki_converter - JSON2XML & XML2JSON Converter

**.NET MAUI Blazor Hybrid** 기반의 크로스 플랫폼 JSON ↔ XML 양방향 변환기입니다.

---

## 1. 솔루션 및 폴더 구조

```text
TikiConverter.sln
├── TikiConverter/                          # .NET MAUI Blazor Hybrid 앱 (UI & 플랫폼 I/O)
│   ├── Components/
│   │   ├── Layout/MainLayout.razor         # 상단 앱바, 다크모드/초기화, MudDrawer
│   │   ├── Pages/Converter.razor           # 메인 2단 분할 변환기 화면 (/)
│   │   ├── Pages/HistoryDialog.razor       # SQLite 저장 내역 조회/불러오기/삭제 모달
│   │   └── _Imports.razor
│   ├── Services/
│   │   ├── Interfaces/IFileService.cs
│   │   └── FileService.cs                  # MAUI FilePicker & CommunityToolkit FileSaver
│   ├── wwwroot/
│   │   ├── index.html                      # Pretendard, JetBrains Mono, MudBlazor 리소스
│   │   └── app.css                         # 라이트/다크 테마, 3단 액션 버튼, 2단 에디터 스타일
│   └── MauiProgram.cs                      # DI 등록 및 CommunityToolkit/MudBlazor 설정
├── TikiConverter.Core/                     # 핵심 도메인 모델 & 변환/저장소 계층
│   ├── Models/
│   │   ├── ConvertDirection.cs
│   │   ├── ConvertHistoryItem.cs           # TB_CONVERT_HISTORY 테이블 매핑
│   │   ├── ConvertOptions.cs
│   │   ├── ConvertResult.cs
│   │   └── FilePickResult.cs
│   └── Services/
│       ├── Interfaces/IConverterService.cs
│       ├── Interfaces/IHistoryRepository.cs
│       ├── ConverterService.cs             # Newtonsoft.Json + System.Xml.Linq 양방향 엔진
│       └── HistoryRepository.cs            # sqlite-net-pcl 비동기 저장소
└── TikiConverter.Tests/                    # xUnit 단위 테스트 프로젝트
    ├── ConverterServiceTests.cs
    └── HistoryRepositoryTests.cs
```

---

## 2. 설치된 NuGet 패키지

- **TikiConverter**
  - `Newtonsoft.Json` (`13.0.4`)
  - `MudBlazor` (`9.14.0`)
  - `CommunityToolkit.Maui` (`17.0.0`)
  - `sqlite-net-pcl` (`1.11.285`)
- **TikiConverter.Core**
  - `Newtonsoft.Json` (`13.0.4`)
  - `sqlite-net-pcl` (`1.11.285`)

---

## 3. 주요 구현 내용

- **양방향 변환 엔진 (`TikiConverter.Core/Services/ConverterService.cs`)**
  - `DetectFormat`: BOM/공백을 제거한 뒤 `{`/`[`(JSON) 또는 `<`(XML) 자동 감지
  - **JSON → XML**: 배열(`JArray`)이나 단일 값(`JValue`) 루트도 지정한 루트 노드명(기본 `Root`)으로 감싸 오류 없이 변환하고, `XmlConvert.VerifyName`으로 유효한 태그명을 검증
  - **XML → JSON**: `JsonConvert.SerializeXNode`를 사용해 XML 속성(`@attribute`) 및 텍스트 노드(`#text`) 손실 없이 매핑
  - 문법 오류 발생 시 `Line` / `Column` 좌표를 추출하여 결과 패널 상단 `MudAlert` 배너에 표시
  - 포맷팅(Pretty Print), 압축(Minify), 샘플 JSON/XML 제공
- **SQLite 로컬 히스토리 (`TikiConverter.Core/Services/HistoryRepository.cs`)**
  - `TB_CONVERT_HISTORY` 테이블에 작업 제목(최대 200자), 변환 방향, 루트 노드명, 원본/결과 데이터, 생성 일시 저장 및 검색·불러오기·삭제 지원
- **네이티브 파일 I/O (`TikiConverter/Services/FileService.cs`)**
  - `FilePicker.Default.PickAsync()`로 `.json`, `.xml`, `.txt` UTF-8 로드 및 확장자 기준 방향 자동 설정, 파일명(확장자 제외)을 작업 제목에 자동 입력
  - `FileSaver.Default.SaveAsync()`로 결과 포맷에 맞는 기본 파일명(`작업제목.xml` / `작업제목.json`) 저장
- **UI 레이아웃 및 메인 화면 (`MainLayout.razor`, `Converter.razor`, `HistoryDialog.razor`, `app.css`)**
  - 상단 헤더(햄버거 메뉴, 다크/라이트 전환, 홈 초기화), 브레드크럼/서브헤더(`[← 목록(히스토리)]`), 3단 대형 액션 버튼(`파일 불러오기`, `파일 내보내기`, `변환 실행`), 3열 옵션 바(`작업 제목`, `변환 방향`, `루트 노드명/들여쓰기`, `저장`), 유틸리티 툴바, 2단 분할 에디터, 하단 상태 표시줄 구현

---

## 4. 빌드 및 테스트 검증 결과

- `dotnet test TikiConverter.Tests\TikiConverter.Tests.csproj`
  - **전체 12개 테스트 통과** (실패 0, 건너뜀 0)
- `dotnet build TikiConverter\TikiConverter.csproj -f net11.0-windows10.0.19041.0 --no-restore`
  - **경고 0개, 오류 0개**로 Windows 타겟 빌드 성공

### Windows 실행 명령

```powershell
dotnet run --project TikiConverter\TikiConverter.csproj -f net11.0-windows10.0.19041.0
```
