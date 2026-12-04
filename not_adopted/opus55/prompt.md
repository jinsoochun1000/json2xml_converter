# 프로젝트 개발 요청서: JSON2XML & XML2JSON Converter

## 1. 프로젝트 개요
- **프로젝트명**: tiki_converter - JSON2XML XML2JSON Converter (JSON ↔ XML 양방향 변환기)
- **프로젝트 타입**: .NET 10 (또는 .NET 9) 기반 **.NET MAUI Blazor Hybrid** (Windows, macOS, Android, iOS 크로스 플랫폼 지원)
- **UI 프레임워크**: MudBlazor (또는 Bootstrap 5 + 커스텀 CSS)
- **디자인 및 레이아웃 컨셉**: 첨부된 참고 스크린샷(`tiki note` UI)의 깔끔한 라이트 테마(연한 회색 배경 `#F8F9FA` + 흰색 카드 패널 + 파란색 포인트 컬러 `#1976D2`) 및 2단 분할 에디터 레이아웃을 그대로 계승하여 구현한다.

---

## 2. 화면(UI) 구성 상세 (참고 스크린샷 기반)

### ① 상단 네비게이션 바 (Header)
- 좌측: 햄버거 메뉴 아이콘 + 앱 로고 아이콘 + 타이틀 **`JSON2XML & XML2JSON Converter`**
- 우측: 다크모드/라이트모드 전환 아이콘, 홈(초기화) 아이콘

### ② 서브 헤더 및 브레드크럼 (Sub-Header)
- 브레드크럼: `Converter > 데이터 변환 > 새 변환 작업`
- 페이지 타이틀: **JSON ↔ XML 변환기** (부제: `JSON과 XML 데이터를 상호 변환하고 파일로 관리합니다.`)
- 우측 버튼: `[← 목록(히스토리)]` (저장된 변환 내역 조회 모달 또는 페이지 이동)

### ③ 메인 액션 툴바 (3단 대형 버튼 영역 - 스크린샷 상단 버튼 배치 참고)
화면 상단에 가로 3등분 비율로 큼직한 액션 버튼을 배치한다.
1. **[📂 파일 불러오기]** (흰색 배경, 파란색 테두리/텍스트): 로컬의 `.json` 또는 `.xml` 파일을 선택하여 좌측 입력 에디터에 로드. 파일 확장자에 따라 변환 방향 자동 감지.
2. **[💾 파일 내보내기]** (흰색 배경, 검은색 테두리/텍스트): 우측 결과 에디터에 변환된 내용을 `.xml` 또는 `.json` 파일로 로컬에 다운로드/저장.
3. **[🔄 변환 실행]** (파란색 배경 `#1976D2`, 흰색 텍스트 - 메인 강조 버튼): 입력된 원본 데이터를 대상 포맷으로 즉시 변환.

### ④ 메타데이터 및 변환 옵션 바 (입력 필드 3열 카드 영역)
스크린샷의 `제목 / 카테고리 / 태그` 3열 입력 카드 구조를 변환기 옵션 영역으로 재구성한다.
1. **작업 제목 (최대 200자) ***: 저장 시 식별할 작업명 입력 (예: `주문 API 응답 데이터 변환`)
2. **변환 방향 선택**: 드롭다운 또는 토글 스위치 (`JSON → XML` / `XML → JSON` / `자동 감지`)
3. **포맷 옵션 / 루트 노드명**: XML 변환 시 사용할 루트 엘리먼트 이름 (기본값: `Root`) 및 들여쓰기(Pretty Print) 여부 체크

### ⑤ 에디터 툴바 (유틸리티 바)
좌우 에디터 상단에 얇은 가로 바 형태로 편의 기능 아이콘 버튼을 배치한다.
- **포맷팅(Pretty Print / 들여쓰기 정렬)**, **압축(Minify / 공백 제거)**, **좌우 내용 스왑(Swap ↔)**, **원본 지우기(Clear)**, **결과 복사(Clipboard Copy)**, **샘플 데이터 삽입(JSON/XML)**

### ⑥ 2단 분할 에디터 영역 (핵심 작업 공간)
스크린샷의 `Markdown 원문`과 `미리보기` 2단 카드 레이아웃을 동일하게 적용한다.
- **좌측 패널 (`원본 데이터 입력`)**:
  - 파란색 세로 바 인디케이터 + 타이틀 **`원본 데이터 (JSON / XML)`**
  - 포커스 시 파란색 테두리(`#1976D2`)가 강조되는 대형 멀티라인 코드 에디터 (`textarea` 또는 Monaco/CodeMirror 연동)
  - 하단 실시간 상태 표시: 글자 수, 줄 수, 현재 감지된 포맷(JSON / XML / 알 수 없음)
- **우측 패널 (`변환 결과`)**:
  - 하늘색 세로 바 인디케이터 + 타이틀 **`변환 결과 (XML / JSON)`**
  - 읽기 전용(또는 편집 가능) 코드 뷰어 영역
  - 문법 오류 발생 시 우측 패널 상단에 직관적인 Alert 배너로 오류 위치(Line/Column)와 사유 표시

### ⑦ 하단 상태 표시줄 (Footer Status Bar)
- 좌측: `Storage: SQLite Local DB · Format: UTF-8`
- 우측: 초록색 뱃지 상태 표시 (`● 준비됨` / `● 변환 완료` / `● 저장됨`)

---

## 3. 핵심 기능 요구사항

1. **기능 1: 양방향 변환 엔진 (`JSON ↔ XML`)**
   - `Newtonsoft.Json` (`JsonConvert.DeserializeXmlNode` / `JsonConvert.SerializeXmlNode`) 또는 `System.Text.Json` + `System.Xml.Linq`를 활용하여 안정적인 양방향 변환을 구현한다.
   - **JSON → XML**: 루트 노드가 여러 개이거나 배열(Array)로 시작하는 JSON도 지정된 루트 노드명(기본 `Root`)으로 감싸서 오류 없이 XML로 변환되도록 예외 처리를 포함한다.
   - **XML → JSON**: XML 속성(`@attribute`)과 텍스트 노드(`#text`)가 손실되지 않고 깔끔하게 JSON으로 매핑되도록 처리한다.
2. **기능 2: 변환 내역 저장 (`[저장]` 버튼 및 SQLite 연동)**
   - 메타데이터 바 우측 또는 툴바에 **[저장]** 버튼을 배치하고, 클릭 시 현재 작업 제목, 변환 방향, 원본 데이터, 변환 결과, 생성 일시를 로컬 SQLite DB(`TB_CONVERT_HISTORY`)에 저장한다.
   - 상단 `[← 목록]` 버튼 클릭 시 저장된 내역을 조회하고 다시 에디터로 불러오거나 삭제할 수 있다.
3. **기능 3: 파일 불러오기 및 파일 내보내기 (MAUI 네이티브 연동)**
   - **파일 불러오기**: .NET MAUI의 `FilePicker.Default.PickAsync()`를 사용하여 `.json`, `.xml`, `.txt` 파일을 선택하고 UTF-8로 읽어 좌측 에디터에 바인딩한다. 파일명(확장자 제외)을 작업 제목에 자동으로 채워준다.
   - **파일 내보내기**: 변환된 결과 포맷에 맞춰 기본 파일명(`작업제목.xml` 또는 `작업제목.json`)을 생성하고, 플랫폼별 파일 저장 다이얼로그(`FileSaver` - CommunityToolkit.Maui 활용)를 통해 원하는 경로에 저장한다.

---

## 4. 아키텍처 및 코드 작성 규칙
- **계층 분리**: UI(`Razor Components`), 비즈니스 로직(`IConverterService`), 데이터 영속성(`IHistoryRepository` - SQLite), 파일 I/O(`IFileService` - MAUI Platform API)를 명확히 분리하여 의존성 주입(DI)으로 연결할 것.
- **폰트 및 스타일**: 가독성이 뛰어난 `Pretendard` 웹폰트와 코드 에디터용 고정폭 폰트(`D2Coding` 또는 `JetBrains Mono`, `Consolas`)를 적용할 것.
- **산출물 요청**:
  1. 전체 솔루션 및 폴더 구조 안내
  2. 필요한 NuGet 패키지 목록 (`Newtonsoft.Json`, `CommunityToolkit.Maui`, `sqlite-net-pcl`, `MudBlazor` 등)
  3. 핵심 서비스(`ConverterService`, `FileService`, `HistoryRepository`) 전체 C# 코드
  4. 메인 화면(`Converter.razor`) 및 레이아웃(`MainLayout.razor`) 전체 코드