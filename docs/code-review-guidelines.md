# Code Review 準則

這份文件是審查 Pull Request 與整體 code review 時的檢查依據。規則本身大多已散在其他文件；這裡把「審查時要看什麼」集中成一份清單，並指回原始出處。原始出處與這裡不一致時，以原始出處為準，並順手修正這份文件。

調整風格時只改這份文件（或它指向的出處），不要另開新的規範文件。

## 怎麼使用

- **作者**：開 PR 前先跑一次「機器把關」的五個命令，再對照「人工審查清單」自查。
- **審查者**：機器已經擋下的項目不必再逐行看，把注意力放在人工審查清單。留言時標出規則編號（例如 `[S1]`），方便討論與日後調整規則。
- **留言分級**：
  - **必須**：違反下方規則或已接受的契約，合併前要修正。
  - **建議**：能讓程式更好，但不修也不違反規則；作者可以自行決定。
  - **提問**：審查者不確定意圖，請作者說明。若答案值得保留，補進程式註解或文件。

## 機器把關（不需人工逐行檢查）

下列項目由工具與 CI 自動擋下；CI 沒過就不需要進入人工審查。

| 項目 | 由誰把關 | 出處 |
| --- | --- | --- |
| 格式、命名、大括號、`readonly` 欄位等程式碼風格 | `dotnet format --verify-no-changes`，以及 build 時的 `EnforceCodeStyleInBuild` | [`.editorconfig`](../.editorconfig) |
| 編譯警告（含 nullable） | `TreatWarningsAsErrors`、`Nullable=enable` | [`Directory.Build.props`](../Directory.Build.props) |
| 相依套件的已知弱點 | `NuGetAuditMode=all`（弱點警告視為錯誤） | [`Directory.Build.props`](../Directory.Build.props) |
| 行尾空白、衝突標記 | `git diff --check` | README「完整驗證」 |
| Central 例外訊息只用固定文字 | `ExceptionMessageConventionTests`（原始碼掃描，屬啟發式檢查） | 設計規格第 11 節 |
| Demo 的 Key Selection 陣列只放在基礎 `appsettings.json` | `DemoAppSettingsConventionTests` | 設計規格第 12.3 節 |
| Linux 與 Windows 都通過以上全部 | CI 矩陣與 `master` ruleset 的必要檢查 | [CI](../.github/workflows/ci.yml)、README「維護與文件」 |

五個驗證命令見 README 的[完整驗證](../README.md#完整驗證)。

## 人工審查清單

### C. 契約與設計一致性

- **C1** 用語符合 [`CONTEXT.md`](../CONTEXT.md) 的 canonical terms（例如 Environment、Configuration Key、Entry Version、Key Selection），不自創同義詞。
- **C2** 行為與 [POC 設計規格](design/config-distribution-poc.md) 一致。改變 HTTP 契約、不變條件或驗證策略時，同一個 PR 要更新設計規格與受影響的測試。
- **C3** 新的取捨要記錄原因：一般決策加進 [Decision Log](decisions/poc-decision-log.md)（`POC-0xx`）；難以逆轉、缺乏背景容易誤解的才升為 [ADR](adr/)。
- **C4** 對 Client 的回應只能新增「舊 Client 略過也不會出錯」的欄位；Client 一定要理解的變更改走新的版本化路由。Central 對請求維持嚴格，繼續以 `unknown_property` 拒絕未知欄位。（[ADR-0003](adr/0003-tolerant-client-strict-central-requests.md)）
- **C5** Central 的錯誤一律經由單一錯誤對應元件輸出 Problem Details；控制器不自行組錯誤本文。呼叫端依 HTTP 狀態與 `code` 分支，新的失敗情況要有穩定的 snake_case `code`，並列進設計規格第 5.2 節的對照表。
- **C6** Client public API 或設定格式改變時，同步更新 [Client 使用說明](../src/Demo.DotnetCore.ConfigService.Client/README.md) 與 package contract 測試。

### S. 安全與不洩漏

- **S1** 設定值、連線字串、金鑰、請求本文、原始輸入、剖析器或例外訊息，不能出現在例外訊息、日誌或錯誤回應中。日誌只記數量、鍵名（設計規格允許的範圍內）、代碼與 `traceId`。（設計規格第 5.2、9.3、11 節）
- **S2** 例外訊息與 Problem Details 的 `detail`／`message` 用固定英文文字，不用字串插值或串接組出訊息。慣例測試只掃 Central，Client 與 Demo 靠人工檢查。
- **S3** 日誌使用結構化訊息範本（具名佔位符），不先用插值組好字串再記錄。
- **S4** 新的管理端點要放在 `ManagementApi` 授權原則之後；不要在程式或設定中加入真正的機密。示範金鑰只出現在 Central 的 `appsettings.Development.json`。（設計規格第 11 節、POC-064）
- **S5** 新的大小、數量或時間限制要有明確上限並寫進設計規格；不要讓外部輸入造成無上限的讀取、重試或等待。

### T. 測試

- **T1** 先在最小且穩定的邊界加測試。能用 deterministic unit 或 integration test 精確驗證的規則，不要只靠 E2E。（README「維護與文件」）
- **T2** 測試依穩定介面與行為組織，不測私有實作細節。（設計規格第 12 節）
- **T3** 時間、延遲、隨機與傳輸透過接縫注入（例如 `TimeProvider`），測試用模擬時間，不用真實 `Sleep` 或依賴執行速度。
- **T4** 修 bug 時先有一個會失敗的測試重現問題。
- **T5** 測試輔助 `FixedRetryJitter` 每次重試從佇列取一個值；有 N 次重試就要給 N 個值，否則測試會卡住而不是失敗。

### D. 程式結構與風格（`.editorconfig` 以外）

以下是沒有工具強制的程式慣例。新程式碼依此撰寫；若要改變，先改這裡再改程式。

- **D1** 類別不強制加 `sealed`。現有程式碼的類別大多是 `sealed`，新程式碼可加可不加，審查時不因此留言。
- **D2** 程式碼註解用中文，說明「為什麼」而不是「做什麼」；註解所依據的決策，引用編號（例如 `// POC-064：...`）或設計規格章節。
- **D3** 測試方法名稱用底線分隔的英文句子，直接描述預期行為，例如 `Unknown_response_members_are_accepted_with_one_warning_after_a_retry`。
- **D4** 取得目前時間一律透過 `TimeProvider`，不直接呼叫 `DateTime.UtcNow`／`DateTimeOffset.UtcNow`。
- **D5** 相依套件的版本只寫在 [`Directory.Packages.props`](../Directory.Packages.props)（Central Package Management），專案檔不寫版本。新增套件時說明為什麼需要。
- **D6** Swagger UI 上的端點、參數與回應說明用中文，集中在 `OpenApiDescriptions`；預設範例使用 `UAT` 環境，避免動到演示資料。（POC-061）

### F. 文件與其他檔案

- **F1** 改變行為、操作方式或指令時，同步更新對應文件：README、[HTTP 演示操作說明](demo/http-demo-guide.md)、`.http` 呼叫檔或知識文章。
- **F2** 文件用中文撰寫；技術名詞保留原文。
- **F3** `docs/knowledge/` 只放可驗證的技術事實，不記錄 Accepted／Deferred 等決策狀態；狀態放 Decision Log 或 ADR。
- **F4** 不新增進度、交接或待辦文件；待辦與進度以 GitHub Issues 與 PR 為準。
- **F5** `.ps1` 存成含 BOM 的 UTF-8（`.editorconfig` 已設定，但編輯器不一定遵守），並在 Windows PowerShell 5.1 與 PowerShell 7 都能執行。
- **F6** 修改 CI job 名稱或矩陣時，同步更新 `master` ruleset 的必要檢查。

### P. 提交與 PR

- **P1** 提交訊息與 PR 標題用 `<前綴>: <中文摘要>`，前綴與 Issue 編號寫法見 [`CLAUDE.md`](../CLAUDE.md#提交訊息)。
- **P2** 一個 PR 只做一件事，或幾個互不相依的小改動；不混入無關的格式整理。
- **P3** PR 說明寫清楚做了什麼、為什麼，以及如何驗證（執行的命令與結果）。
- **P4** 堆疊 PR 開始合併前，先把後面所有 PR 的 base 改成 `master`。

## 調整這份準則

- 新增或修改規則時，在 PR 說明寫出原因；規則若源自某個決策，在條目後面附上出處。
- 規則編號只增不改；刪除的規則保留編號不再重用，避免舊的審查留言指向錯的規則。
- 某條人工規則若能改成工具檢查（`.editorconfig`、分析器或慣例測試），改完後把它移到「機器把關」。
