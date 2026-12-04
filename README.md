# OrderManagement

提供商品建檔、庫存維護與訂單管理功能。使用 .NET 10 LTS、ASP.NET Core MVC、Razor 與 Bootstrap，資料存取採 EF Core 10 和 PostgreSQL。測試使用 xUnit 與 Moq。

## 使用 Docker Compose 啟動

安裝 Docker Desktop，或使用支援 Linux 容器及 Docker Compose 的 Docker 環境。從複製下來的專案根目錄執行：

```bash
docker compose up -d --build
```

首次啟動會等待 PostgreSQL 通過健康檢查，再套用既有 Migration 並建立兩筆種子商品。網站僅綁定本機 5080，資料庫僅供 Compose 網路內的服務使用。[MVC 網站](http://localhost:5080) · [Swagger UI](http://localhost:5080/swagger)

```bash
docker compose ps
docker compose logs -f web
docker compose down
```

一般 `down` 會保留 PostgreSQL 的 named volume，下次啟動可繼續使用原資料。**只有確定要重置展示資料時才執行 `docker compose down -v`，這會刪除本 Compose 專案的持久化資料。**

Compose 預設資料庫為 `order_demo`，帳號為 `order_demo_app`，密碼為 `local_demo_only`。這組公開帳密僅供本機展示，不可用於正式環境。首次初始化前可用環境變數或根目錄的 `.env` 設定 `OM_DEMO_DB`、`OM_DEMO_USER`、`OM_DEMO_PASSWORD`。預設即可啟動，`.env` 已列入 Git 忽略清單。已有資料的 volume 會沿用初始化時建立的帳密。

## 專案分工

| 專案 | 職責 |
| --- | --- |
| OrderManagement.Web | Controller、表單 ViewModel、繁體中文畫面、DI 註冊與網站啟動 |
| OrderManagement.Application | 商品與訂單 Service、輸入與查詢 DTO、Repository 介面、商業例外 |
| OrderManagement.Domain | 商品、訂單、訂單明細與訂單狀態 |
| OrderManagement.Infrastructure | PostgreSQL DbContext、Repository 實作、Migration 與初始商品 |
| OrderManagement.UnitTests | 以 Mock Repository 驗證商品與訂單的讀寫流程與商業規則 |

Application 參考 Domain。Infrastructure 實作 Application 定義的介面，由 Web 在啟動時註冊。每個 HTTP 請求使用各自的 DbContext。

## 非 Docker 本機開發

安裝 .NET 10 SDK，在包含 `OrderManagement.slnx` 的目錄開啟 PowerShell。先備妥獨立的 PostgreSQL 16 資料庫並設定連線，再使用 Visual Studio F5 或以下指令。若 Compose 正在使用 5080，請先停止 Compose 或改用其他本機開發連接埠。

```powershell
# 先啟動 PostgreSQL 16 並建立 ordermanagement 資料庫。
# 輸入完整連線字串，格式為 Host=localhost;Port=5432;Database=ordermanagement;Username=<使用者>;Password=<密碼>
$env:ConnectionStrings__Products = [System.Net.NetworkCredential]::new('', (Read-Host 'PostgreSQL 連線字串' -AsSecureString)).Password
dotnet --info
dotnet restore
dotnet build --no-restore
dotnet test --no-build
dotnet run --project OrderManagement.Web --no-build
```

預設開發網址為 `http://localhost:5080`。從清單可依編號或名稱搜尋，點選商品名稱可查看詳細資料。新增、編輯及確認刪除皆透過含防偽權杖的 POST 表單送出。

## 資料庫與 Migration

Compose 透過 `Database__ApplyMigrations=true` 啟用啟動遷移。容器外的 F5 與 `dotnet run` 延續原有預設，啟動時會套用待執行的 Migration。明確設為 `false` 可略過啟動遷移。連線由 ASP.NET Core 的 ConnectionStrings:Products 設定取得。首次套用 Migration 會新增無線鍵盤與零庫存的旅行滑鼠，方便驗證刪除限制。

需要在啟動前更新資料庫，或檢查目前 Migration 時，從方案目錄使用專案內的 EF CLI 工具清單。

```powershell
dotnet tool restore
dotnet tool run dotnet-ef database update --project OrderManagement.Infrastructure --startup-project OrderManagement.Web
dotnet tool run dotnet-ef migrations list --project OrderManagement.Infrastructure --startup-project OrderManagement.Web
```

## 商業規則與測試

- 編號與名稱必填並去除前後空白，編號以大寫儲存。編號不可重複，修改時排除商品本身。
- 價格須大於零，庫存須為非負整數。只有庫存為零且未被訂單引用的商品可刪除。
- 從導覽列的「訂單管理」建立多商品訂單。後端依商品當下單價計算明細與總額，將訂單、明細與扣庫存一併儲存。日後調價仍保留下單時的金額。
- 已成立訂單可取消或出貨。取消與回補庫存在同一次儲存完成，出貨只變更訂單。資料庫更新會檢查原訂單狀態與涉及異動的商品版本；發生衝突時整筆回滾，請重新載入確認。
- 建立與異動時間由 Service 寫入 UTC。修改保留建立時間，找不到商品時中止修改或刪除。
- 資料庫以唯一索引處理同時寫入相同編號的競爭。寫入期間若庫存或異動時間改變，會提示重新載入商品。
- 商品編輯表單保留開啟時的版本。送出前若已有商品修改、下單扣庫存或取消回補，系統會拒絕舊資料，請重新載入商品後再編輯。
- 執行 `dotnet test` 即可執行單元測試。測試涵蓋查詢、正規化、重複編號、價格與庫存邊界，以及驗證失敗時不得寫入的情境，無須建立 PostgreSQL 資料庫。

## REST API

以既有 Development 啟動設定執行 Web 後，可開啟 [Swagger UI](http://localhost:5080/swagger) 操作 API，或讀取 [OpenAPI v1 文件](http://localhost:5080/swagger/v1/swagger.json)。兩者僅在 Development 提供。

API 與 MVC 共用 ProductService、OrderService 及其 Repository，依相同規則計價、扣補庫存與檢查併發。本專案供本機展示，目前未提供身分驗證與授權。

修改商品時，將 GET 回傳的 `updatedAt` 原值放入 PUT 的 `originalUpdatedAt` 欄位。請保留 UTC 字串的 `Z` 與完整小數秒。如果 GET 回傳 `null`，請明確傳入 `"originalUpdatedAt": null`。省略欄位或格式錯誤會收到 HTTP 400，版本過期會收到 HTTP 409。收到 409 後請重新取得商品並確認最新庫存再送出。

| 方法 | 路徑 | 用途 |
| --- | --- | --- |
| GET | `/api/products` | 商品列表，可用 `term` 搜尋 |
| GET | `/api/products/{id}` | 商品詳細資料 |
| POST | `/api/products` | 新增商品 |
| PUT | `/api/products/{id}` | 修改商品 |
| DELETE | `/api/products/{id}` | 刪除商品 |
| GET | `/api/orders` | 訂單列表，可用 `orderNo` 搜尋及 `status` 篩選 |
| GET | `/api/orders/{id}` | 訂單詳細資料 |
| POST | `/api/orders` | 建立訂單，`items` 每項提供 `productId` 與 `quantity` |
| POST | `/api/orders/{id}/cancel` | 取消訂單 |
| POST | `/api/orders/{id}/ship` | 訂單出貨 |
