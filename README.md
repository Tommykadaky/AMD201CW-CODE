# TreeO – Smart Plant Care Companion

TreeO is a plant-care web app built with a microservices architecture for the AMD201 group project.

**Features:** a personal garden with a watering streak, watering reminders adjusted to the local weather forecast, the TreeO AI assistant (Google Gemini) for care advice and likely causes of plant problems, a community with posts, user profiles and private messages, in-app notifications, and a soil-moisture sensor with a water pump on an ESP32.

**Architecture:** 8 ASP.NET Core (.NET 10) services behind a YARP API Gateway: Identity, Garden, Reminder, Notification, AI Assistant, Forum, Sensor and the Gateway itself. Each service owns its own PostgreSQL database, and services exchange events through RabbitMQ. The client is a React Native Web + Expo app that runs in the browser. CI/CD runs on GitHub Actions. Details: [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md).

---

Dự án nhóm AMD201. Hướng dẫn này giúp **bất kỳ ai** clone về và chạy được trên máy Windows, kể cả bật TreeO AI bằng API key miễn phí của chính mình.

**Cách nhanh (khuyên dùng):** cài phần mềm ở **Phần 1**, rồi làm **[Bắt đầu nhanh](#bắt-đầu-nhanh-khuyên-dùng)** (khoảng 10 phút, script tự làm hết). Phần 2 và Phần 3 là cách làm tay từng bước, chỉ cần khi muốn hiểu kỹ hoặc khi script báo lỗi.

**Tài liệu khác:**
- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) – kiến trúc hệ thống (tiếng Anh, dùng được cho báo cáo)
- [`docs/API.md`](docs/API.md) – danh sách mọi API
- [`docs/DEPLOY.md`](docs/DEPLOY.md) – chạy cả hệ thống bằng Docker, CI/CD, deploy lên server
- [`HUONG-DAN.md`](HUONG-DAN.md) – chạy nhanh và phần việc của từng người (Tâm, Thân, Nguyên Lê)

---

## Phần 1. Cài phần mềm bắt buộc (chỉ làm 1 lần)

| Phần mềm | Dùng để | Tải ở đâu | Kiểm tra (gõ trong terminal) |
|---|---|---|---|
| **Git** + **GitHub Desktop** | Tải code về, đẩy code lên | desktop.github.com | `git --version` |
| **.NET 10 SDK** | Build và chạy backend C# | dotnet.microsoft.com → chọn **SDK**, bản Windows x64 | `dotnet --version` → ra `10.x.x` |
| **Docker Desktop** | Chạy Postgres và RabbitMQ | docker.com/products/docker-desktop | `docker -v` |
| **Node.js** (bản LTS) | Chạy app web | nodejs.org → nút **LTS** | `node -v` |
| **VS Code** | Viết code | code.visualstudio.com | |

**Extension trong VS Code** (bấm `Ctrl + Shift + X` để tìm):
- **C# Dev Kit** (Microsoft)
- **Docker** hoặc **Container Tools** (Microsoft)
- **REST Client** (Huachao Mao) – để test API

**Nếu cài Docker báo lỗi "Virtual Machine Platform"**: mở PowerShell bằng **Run as administrator**, gõ `wsl --install`, khởi động lại máy, rồi cài lại Docker Desktop.

**Cài công cụ tạo bảng database** (chỉ cần khi sửa Models, nhưng cài luôn cho đủ):
```powershell
dotnet tool install --global dotnet-ef
```

---

## Bắt đầu nhanh (khuyên dùng)

Làm sau khi đã cài xong phần mềm ở Phần 1. Cài xong nhớ **mở terminal mới** để máy nhận các lệnh vừa cài.

**Bước 1. Tải code về.** Trong GitHub Desktop: **File → Clone repository → URL**, dán `https://github.com/Tommykadaky/AMD201CW-CODE`, chọn thư mục lưu, bấm **Clone**.

**Bước 2. Lấy API key Gemini cho TreeO AI (miễn phí, khoảng 2 phút).**
1. Vào **aistudio.google.com** và đăng nhập bằng tài khoản Google.
2. Bấm **Get API key** (menu bên trái), rồi **Create API key**. Nếu được hỏi chọn project thì chọn project có sẵn hoặc tạo mới.
3. Bấm copy key vừa tạo. Giao diện Google có thể hơi khác theo thời gian, nhưng luôn có mục **API keys**.

Không có key thì vẫn chạy được mọi thứ, chỉ riêng TreeO AI báo *"missing API key"*. **Không** dán key vào code, file commit hay GitHub (repo công khai, key sẽ bị lộ).

**Bước 3. Cài đặt tự động (chỉ làm 1 lần).** Mở **Docker Desktop**, chờ hiện **Engine running**. Mở PowerShell trong thư mục vừa clone (trong VS Code: **Terminal → New Terminal**) và chạy, thay `DAN_KEY_VAO_DAY` bằng key ở bước 2:

```powershell
powershell -ExecutionPolicy Bypass -File .\dev-setup.ps1 -GeminiApiKey DAN_KEY_VAO_DAY
```

Script tự: kiểm tra phần mềm, tạo `infra/.env` với mật khẩu mặc định, lưu mật khẩu database/RabbitMQ và API key vào `dotnet user-secrets` (lưu riêng trên máy, không nằm trong code), build backend và cài thư viện cho app. Thành công khi thấy `Setup finished`.

**Bước 4. Chạy.** Mở thư mục `tools` và nhấp đúp **`start-app.cmd`**. Script tự bật database, RabbitMQ, các service và app web. Đợi 1–2 phút (lần đầu lâu hơn), rồi mở **http://localhost:8081** trên trình duyệt.

**Bước 5. Dùng thử.** Bấm **Create an account** để đăng ký (hoặc đăng nhập Admin `admin@treeo.local` / `Admin@12345`), vào tab **AI** hỏi thử "Lịch tuần cho cây Kim Tiền", và xem tab **Community**.

**Kiểm tra AI tự động (không bắt buộc):** nhấp đúp `tools\test-ai.cmd`. Script khởi động lại các service, chạy unit test và hỏi AI thật, cuối cùng báo `TREEO AI WORKS` nếu mọi thứ ổn.

**Tắt:** đóng các cửa sổ đen tên service và cửa sổ `app`. Lần sau chỉ cần làm lại Bước 4.

| Gặp | Cách xử lý |
|---|---|
| `dotnet`, `node` hoặc `docker` "is not installed" | Cài phần mềm còn thiếu ở Phần 1, mở **terminal mới**, chạy lại Bước 3. |
| Build báo `.slnx ... unrecognized` | Máy chưa có **.NET 10 SDK** (kiểm tra `dotnet --list-sdks`). Cài .NET 10 SDK rồi chạy lại. |
| AI báo *"missing API key"* | Chạy lại Bước 3 với key, rồi đóng các cửa sổ service và làm lại Bước 4. |
| AI báo hết lượt / quá nhiều yêu cầu | Gói miễn phí giới hạn số câu hỏi mỗi phút. Đợi một lát rồi hỏi lại. |
| Trang `localhost:8081` không mở | Đợi thêm 1 phút rồi tải lại trang. Xem cửa sổ `app` có báo lỗi không. |

Chi tiết từng phần việc (đã làm gì, code chạy thế nào): [`HUONG-DAN.md`](HUONG-DAN.md).

---

## Phần 2. Làm tay: tải code và tạo file `.env` (không cần nếu đã làm Bắt đầu nhanh)

**1. Clone repo**

Trong GitHub Desktop: **File → Clone repository** → chọn repo của nhóm → chọn thư mục lưu → **Clone**.

Mở thư mục vừa clone bằng VS Code (**File → Open Folder**).

**2. Tạo file `.env`**

Trong thư mục `infra/` có file `.env.example`. Copy nó thành file mới tên **`.env`** (có dấu chấm ở đầu, không có đuôi):

```powershell
cd infra
copy .env.example .env
cd ..
```

**3. Đặt mật khẩu trong `.env`**

Mở `infra/.env`, đổi 2 chỗ `doi_mat_khau_nay` thành mật khẩu bạn tự đặt (viết liền, không dấu, không dấu cách):

```
POSTGRES_USER=treeo
POSTGRES_PASSWORD=mat_khau_cua_ban
RABBITMQ_USER=treeo
RABBITMQ_PASSWORD=mat_khau_cua_ban
```

Mật khẩu này **chỉ dùng trên máy bạn**, không cần giống ai. File `.env` đã bị `.gitignore` chặn nên sẽ không lên GitHub.

> **Nhớ kỹ mật khẩu Postgres**: Postgres chỉ đọc mật khẩu ở lần chạy đầu tiên. Lỡ đổi `.env` sau đó thì xem mục Lỗi hay gặp bên dưới.

---

## Phần 3. Làm tay: chạy từng service (không cần nếu đã làm Bắt đầu nhanh)

### 3.1. Bật database và RabbitMQ

Mở **Docker Desktop**, chờ góc dưới trái hiện **Engine running**.

Trong VS Code mở terminal (`Ctrl + ~`), đang ở thư mục gốc dự án:

```powershell
cd infra
docker compose up -d
cd ..
```

Thành công khi thấy `Container treeo-postgres Started` và `Container treeo-rabbitmq Started`. Trong Docker Desktop, nhóm `infra` có chấm xanh.

Từ lần sau chỉ cần mở Docker Desktop là 2 container này tự chạy lại.

### 3.2. Khai báo mật khẩu database cho Identity service (chỉ làm 1 lần)

```powershell
cd services/identity/Identity.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=identity_db;Username=treeo;Password=MAT_KHAU_POSTGRES"
```

Thay `MAT_KHAU_POSTGRES` bằng đúng `POSTGRES_PASSWORD` trong `infra/.env`.

Mật khẩu này được lưu riêng trên máy, **không nằm trong code**.
**Không** sửa mật khẩu trong `appsettings.Development.json`, để nguyên chữ mẫu `DOI_THANH_POSTGRES_PASSWORD_TRONG_ENV`.

### 3.3. Chạy Identity service

Vẫn ở thư mục `services/identity/Identity.Api`:

```powershell
dotnet run
```

Thành công khi thấy:
```
Admin admin@treeo.local created.
Now listening on: http://localhost:5101
```

- Lần đầu sẽ có dòng `fail: ... __EFMigrationsHistory` → **bình thường**, EF tự tạo bảng.
- Mở `http://localhost:5101` trên trình duyệt ra 404 → **bình thường**, đây là API, không có trang web.
- Để nguyên terminal này chạy. Muốn tắt thì bấm `Ctrl + C`.

### 3.4. Test API

1. Mở file `services/identity/Identity.Api/Identity.Api.http`
2. Bấm chữ **Send Request** phía trên từng request, lần lượt từ 1 đến 9
3. Xem kết quả ở khung bên phải

| Request | Kết quả đúng |
|---|---|
| 1. Đăng ký | `200` (bấm lần 2 ra `409` vì email đã có, bỏ qua) |
| 2. Đăng nhập User | `200` |
| 3. Xem `/me` | `200` |
| 4. User gọi API Admin | `403` – đúng, User không có quyền |
| 5. Đăng xuất | `204` |
| 6. Dùng lại token đã đăng xuất | `401` – đúng, đã đăng xuất |
| 7. Đăng nhập Admin | `200`, role là Admin |
| 8. Admin xem danh sách user | `200` |
| 9. Đăng xuất Admin | `204` |

---

## Mỗi ngày làm việc

1. Mở Docker Desktop
2. GitHub Desktop: bấm **Fetch origin** / **Pull origin** để lấy code mới nhất
3. Tạo nhánh mới cho việc mình làm: **Current branch → New branch**, đặt tên kiểu `feature/ten-viec`
4. Chạy cả hệ thống: nhấp đúp `tools\start-app.cmd` (hoặc chỉ chạy service đang làm bằng `dotnet run`)
5. Làm xong: **Commit** → **Push** → **Create Pull Request** cho nhóm xem rồi mới merge vào `main`

**Không commit thẳng vào `main`.** Trước khi commit, kiểm tra danh sách file **không có** `.env`, `bin/`, `obj/`, `.vs/`.

---

## Tài khoản và đăng nhập

- Tài khoản Admin để thử (chỉ dùng local): `admin@treeo.local` / `Admin@12345`. Khi deploy thật phải đổi mật khẩu này và `Jwt:Key`.
- Gọi API cần đăng nhập thì gửi kèm header `Authorization: Bearer <accessToken>`. Access token sống 60 phút, refresh token sống 7 ngày.
- Danh sách đầy đủ API của mọi service: [`docs/API.md`](docs/API.md).

---

## Các địa chỉ trên máy

| Địa chỉ | Là gì |
|---|---|
| `http://localhost:5100` | **API Gateway** – cổng chung, app chỉ cần gọi cổng này (`EXPO_PUBLIC_GATEWAY_URL`) |
| `http://localhost:5100/health/all` | Kiểm tra mọi service còn sống không |
| `http://localhost:5101` | Identity service (API) |
| `http://localhost:5103` | Garden (chuỗi tưới cây) |
| `http://localhost:5104` | Reminder (thời tiết) |
| `http://localhost:5105` | Notification (thông báo) |
| `http://localhost:5106` | AI Assistant |
| `http://localhost:5107` | Forum |
| `http://localhost:5182` | Sensor (cảm biến độ ẩm + máy bơm) |
| `http://localhost:15672` | Trang quản lý RabbitMQ, đăng nhập bằng user/mật khẩu RabbitMQ trong `.env` |
| `localhost:5432` | Postgres (không mở bằng trình duyệt) |

Chạy Gateway: `cd services/gateway/Gateway.Api` rồi `dotnet run` (không cần database). Muốn chạy **cả hệ thống bằng Docker** thay vì mở nhiều terminal: xem `docs/DEPLOY.md`.

---

## Lỗi hay gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `password authentication failed for user "treeo"` | Mật khẩu user-secrets khác mật khẩu Postgres | Chạy lại `dev-setup.ps1` (Bắt đầu nhanh, Bước 3) để đặt lại theo `infra/.env`, hoặc lệnh `dotnet user-secrets set` ở mục 3.2 |
| Vẫn lỗi trên dù mật khẩu đã giống `.env` | Đổi `.env` sau khi Postgres đã tạo, Postgres vẫn giữ mật khẩu cũ | `docker exec -it treeo-postgres psql -U treeo -d postgres -c "ALTER USER treeo WITH PASSWORD 'MAT_KHAU';"` |
| `file is locked by "Identity.Api"` khi build | Service đang chạy ở đâu đó | `Ctrl + C` ở terminal đang chạy, hoặc `Get-Process Identity.Api \| Stop-Process` |
| Không kết nối được database | Docker chưa mở hoặc container chưa chạy | Mở Docker Desktop, kiểm tra `treeo-postgres` có chấm xanh |
| Không thấy chữ **Send Request** trong file `.http` | Chưa cài REST Client | Cài extension rồi đóng file mở lại |
| Có container lạ tên ngẫu nhiên (vd `cranky_xxx`) trong Docker | Lỡ bấm Run trên image | Xóa nó đi, chỉ giữ nhóm `infra` |

**Lưu ý quan trọng:**
- Tắt database: `docker compose down` (trong thư mục `infra`), dữ liệu vẫn giữ.
- **Không dùng `docker compose down -v`**, chữ `-v` sẽ xóa sạch dữ liệu database.

---

## Khi sửa Models (thêm cột, thêm bảng)

Tắt service trước (`Ctrl + C`), rồi trong thư mục của service đó:

```powershell
dotnet ef migrations add TenThayDoi -o Data/Migrations
```

Commit cả thư mục `Data/Migrations`. Người khác pull về chỉ cần `dotnet run`, bảng tự cập nhật.
