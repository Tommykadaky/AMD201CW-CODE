# Hướng dẫn dự án TreeO

Tài liệu chung cho cả nhóm: cách chạy dự án, và phần việc của từng người (đã làm gì, cách test, code hoạt động thế nào, câu hỏi giảng viên có thể hỏi). Cách cài đặt chi tiết từ đầu nằm trong [`README.md`](README.md).

| Phần | Người làm | Nội dung |
|---|---|---|
| [Phần 1](#phần-1-tâm-security-settings-community) | Tâm | Đăng nhập & bảo mật (Identity), Settings, Community (Forum: bài viết, follow, trang cá nhân, nhắn tin) |
| [Phần 2](#phần-2-thân-thời-tiết-chuỗi-tưới-cây-thông-báo-rabbitmq-ai-chat) | Thân | Thời tiết (Reminder), chuỗi tưới cây (Garden), thông báo qua RabbitMQ (Notification), TreeO AI |
| [Phần 3](#phần-3-nguyên-lê-cảm-biến-độ-ẩm-máy-bơm-thông-báo-bơm) | Nguyên Lê | Cảm biến độ ẩm ESP32, máy bơm, Sensor service, thông báo bơm |

App chạy trên **trình duyệt web** (Expo + React Native Web), backend gồm nhiều microservice ASP.NET Core.

---

## Chạy nhanh

**Lần đầu trên một máy:**
1. Cài Docker Desktop, .NET 10 SDK, Node.js (xem `README.md` Phần 1).
2. Mở PowerShell ở thư mục repo, chạy `powershell -ExecutionPolicy Bypass -File .\dev-setup.ps1 -GeminiApiKey <key>`. Lệnh này tạo `infra/.env`, đặt mật khẩu database/RabbitMQ cho mọi service bằng user-secrets, lưu API key Gemini cho TreeO AI và build thử. Key tự tạo miễn phí ở aistudio.google.com (các bước trong `README.md`, mục Bắt đầu nhanh) hoặc nhận riêng từ nhóm trưởng; **không** đưa vào code hay GitHub.

**Mỗi lần làm việc:**
- Nhấp đúp `tools\start-app.cmd`: tự bật Docker, các service và app web, rồi mở `http://localhost:8081`.
- Hoặc `start-all.ps1` để chạy toàn bộ trong các cửa sổ riêng.
- Kiểm tra TreeO AI: nhấp đúp `tools\test-ai.cmd` (khởi động lại service, chạy unit test và hỏi AI thật).

---

## Phần 1. Tâm: Security, Settings, Community

Tài liệu này giải thích code đã làm cho 3 phần việc của Tâm, cách chạy, cách test, và từng file làm gì. Mục tiêu là đọc xong thì hiểu được code và tự trả lời được khi giảng viên hỏi.

---

### 1. Đã làm những gì

| Phần | Tính năng | Ở đâu |
|---|---|---|
| **Security** | Đăng ký, đăng nhập, đăng xuất, phân quyền User/Expert/Admin (đã có từ trước) | `services/identity` |
| | **Mới:** đổi mật khẩu, đổi xong thì các máy khác bị đăng xuất | `services/identity` + app |
| | **Mới:** app tự gia hạn token khi hết hạn, người dùng không bị văng ra | `frontend/mobile/src/auth/AuthContext.tsx` |
| | **Mới:** danh sách trang web được gọi API (CORS) để trong file cấu hình | `appsettings.json` của từng service |
| **Settings** | Đổi ngôn ngữ EN/VI, **lưu lại** khi mở app lần sau | `frontend/mobile/src/i18n` |
| | Màn **đổi mật khẩu** | `frontend/mobile/src/app/change-password.tsx` |
| | Đăng xuất, hiện tên/email/vai trò thật | `frontend/mobile/src/app/(tabs)/settings.tsx` |
| **Community** | **Forum service mới**: lưu bài, lượt tim, theo dõi vào database `forum_db` | `services/forum` |
| | Xem bài: Tất cả / Chuyên gia / Đang theo dõi | app + Forum |
| | Huy hiệu **Verified Expert** cho bài của chuyên gia | app + Forum |
| | Tim / bỏ tim, theo dõi / bỏ theo dõi | app + Forum |
| | Đăng bài, xóa bài của mình (Admin xóa được mọi bài) | app + Forum |

**Chưa làm (ngoài phạm vi):** bình luận và đăng ảnh trong bài viết. Ô ảnh mẫu và số bình luận trong mockup đã được bỏ khỏi app vì chưa có backend.

---

### 2. Cài đặt lần đầu

Làm sau khi đã chạy được Identity theo `README.md` ở thư mục gốc.

#### 2.1. Cập nhật Identity

Chép đè các file mới vào `services/identity/Identity.Api/`. Không cần cài thêm package hay tạo migration, vì không đổi bảng nào.

#### 2.2. Cài Forum service

1. Chép các file mới vào `services/forum/Forum.Api/`
2. Xóa 2 file mẫu: `Controllers/WeatherForecastController.cs` và `WeatherForecast.cs`
3. Cài package:
   ```powershell
   cd services/forum/Forum.Api
   dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
   dotnet add package Microsoft.EntityFrameworkCore.Design
   dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
   ```
4. Khai báo mật khẩu database (giống Identity nhưng database là `forum_db`):
   ```powershell
   dotnet user-secrets init
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=forum_db;Username=treeo;Password=MAT_KHAU_POSTGRES"
   ```
5. Tạo bảng:
   ```powershell
   dotnet ef migrations add InitialCreate -o Data/Migrations
   ```
6. Chạy:
   ```powershell
   dotnet run
   ```
   Thành công khi thấy `Created 3 sample posts for Forum` và `Now listening on: http://localhost:5107`.

#### 2.3. Cập nhật app

Chạy lại `tools\start-app.cmd` (hoặc `npx expo start --web -c` trong `frontend/mobile`). App chạy trên trình duyệt cùng máy nên không cần cấu hình địa chỉ.

#### Mỗi lần làm việc cần chạy

1. Docker Desktop
2. Identity: `dotnet run` trong `services/identity/Identity.Api` (cổng 5101)
3. Forum: `dotnet run` trong `services/forum/Forum.Api` (cổng 5107)
4. App: `npx expo start --web` trong `frontend/mobile` (hoặc nhấp đúp `tools\start-app.cmd` để chạy tất cả)

---

### 3. Test

#### Bằng file `.http` (REST Client)

**Identity**: mở `Identity.Api.http`, chạy request 1–9 như cũ.

**Forum**: mở `services/forum/Forum.Api/Forum.Api.http`, chạy lần lượt 1–12:

| Request | Kết quả đúng | Chứng minh điều gì |
|---|---|---|
| 1. Đăng nhập | `200` | Lấy token để dùng cho các request sau |
| 2. Tất cả bài | `200`, 3 bài mẫu | Forum đọc được token của Identity |
| 3. Chỉ chuyên gia | `200`, 2 bài | Bộ lọc Expert |
| 4. Đăng bài | `201` | Tạo bài, tên tác giả lấy từ token |
| 5. Tim | `likeCount: 1` | |
| 6. Bỏ tim | `likeCount: 0` | |
| 7. Theo dõi Linh Tran | `204` | |
| 8. Tab Following | Chỉ bài của Linh Tran | Bộ lọc Following |
| 9. Tự theo dõi mình | `400` | Chặn trường hợp vô lý |
| 10. Xóa bài của mình | `204` | |
| 11. Xóa bài người khác | `403` | **Phân quyền**: chỉ chủ bài hoặc Admin |
| 12. Không gửi token | `401` | **Bảo mật**: không đăng nhập thì không vào được |

#### Trên app

1. Đăng nhập → tab Community thấy 3 bài mẫu
2. Bấm Expert Guides → chỉ còn bài có huy hiệu Verified Expert
3. Tim một bài → số tăng, tim đỏ; bấm lại → bỏ tim
4. Follow Minh Pham → sang tab Following chỉ thấy bài của Minh
5. Create post → viết → Post → bài hiện đầu danh sách, có chữ "You" và nút "Delete post"
6. Settings → Change password: nhập sai mật khẩu cũ → báo lỗi; nhập đúng → "Password changed"
7. Settings → VI → tắt app mở lại → vẫn tiếng Việt
8. Đăng xuất → đăng nhập bằng mật khẩu mới

---

### 4. Code hoạt động thế nào

#### 4.1. Forum biết người gọi là ai bằng cách nào?

Forum **không hỏi Identity** và **không đọc database của Identity**. Nó chỉ kiểm tra token:

```
App đăng nhập → Identity cấp token (có id, tên, role, ký bằng Jwt:Key)
App gọi Forum kèm token → Forum kiểm tra chữ ký bằng CÙNG Jwt:Key
  → chữ ký đúng: tin thông tin trong token (id, tên, role)
  → chữ ký sai / hết hạn: trả 401
```

Đây là điểm quan trọng của microservices: mỗi service độc lập, không gọi qua lại khi không cần. Vì vậy `Jwt:Issuer`, `Jwt:Audience`, `Jwt:Key` của Forum phải **giống hệt** Identity. Khác nhau một ký tự là Forum trả 401 cho mọi request.

File liên quan:
- `Forum.Api/Program.cs`: phần `AddJwtBearer` cấu hình kiểm tra token
- `Forum.Api/Services/CurrentUser.cs`: đọc id, tên, role từ token

#### 4.2. Database của Forum

`Forum.Api/Models/Post.cs` có 3 bảng:

| Bảng | Cột chính | Ghi chú |
|---|---|---|
| `Posts` | Id, AuthorId, AuthorName, AuthorRole, Content, CreatedAt | Tên và role tác giả **chép** từ token lúc đăng bài |
| `PostLikes` | PostId + UserId (khóa chính 2 cột) | Khóa 2 cột nên 1 người không thể tim 1 bài 2 lần |
| `Follows` | FollowerId + FolloweeId (khóa chính 2 cột) | A theo dõi B |

Vì sao chép tên tác giả vào bài thay vì hỏi Identity? Vì mỗi service có database riêng (`identity_db`, `forum_db`), Forum không được đọc bảng `Users` của Identity. Đánh đổi: nếu người dùng đổi tên, bài cũ vẫn hiện tên cũ. Nên ghi điểm này vào report như một trade-off của database-per-service.

`Data/ForumDbContext.cs` cấu hình khóa, chỉ mục, và **xóa bài thì xóa luôn lượt tim** (`OnDelete(Cascade)`).

#### 4.3. Các API của Forum (`Controllers/ForumController.cs`)

Cả controller có `[Authorize]` nên mọi API đều cần token.

| API | Làm gì |
|---|---|
| `GET /api/forum/posts?filter=all\|experts\|following` | Lấy 50 bài mới nhất. Mỗi bài trả kèm `likeCount`, `likedByMe`, `isMine`, `followingAuthor` tính sẵn cho người đang xem |
| `POST /api/forum/posts` | Đăng bài (tối đa 1000 ký tự) |
| `DELETE /api/forum/posts/{id}` | Xóa: chủ bài hoặc Admin, người khác bị `403` |
| `POST` / `DELETE /api/forum/posts/{id}/like` | Tim / bỏ tim. Tim 2 lần không lỗi, vẫn tính 1 |
| `POST` / `DELETE /api/forum/follows/{authorId}` | Theo dõi / bỏ theo dõi. Tự theo dõi mình → `400` |

`ForumSeeder.cs` tạo 3 bài mẫu khi database trống và `SeedSamplePosts` là `true` (chỉ bật trong Development).

#### 4.4. Đổi mật khẩu (Identity)

`PUT /api/auth/password`, file `Services/AuthService.cs`, hàm `ChangePasswordAsync`:

1. Kiểm tra mật khẩu cũ bằng `BCrypt.Verify`. Sai → `400`
2. Mật khẩu mới trùng mật khẩu cũ → `400`
3. Băm mật khẩu mới bằng BCrypt, lưu lại
4. **Thu hồi tất cả refresh token** → mọi máy khác bị đăng xuất khi token của chúng hết hạn
5. Cấp token mới cho máy đang dùng để không bị văng ra

Bước 4 là lý do bảo mật: nếu ai đó đã lấy được mật khẩu cũ và đang đăng nhập ở máy khác, đổi mật khẩu sẽ đá họ ra.

#### 4.5. App tự gia hạn token (`src/auth/AuthContext.tsx`)

Access token sống 60 phút, refresh token sống 7 ngày. Hàm `authFetch` bọc mọi lời gọi API cần đăng nhập:

```
Trước khi gọi: token còn < 30 giây → gọi /api/auth/refresh lấy token mới trước
Gọi API kèm token
  → Server trả 401 (token hết hạn) → refresh 1 lần → gọi lại
  → Refresh cũng thất bại (đã quá 7 ngày, hoặc vừa đổi mật khẩu ở máy khác) → đăng xuất
```

`refreshing` (biến `useRef`) đảm bảo nếu 3 request cùng hết hạn một lúc thì chỉ gọi refresh **1 lần**, không phải 3.

#### 4.6. Lưu trữ trên máy (`src/auth/storage.ts`)

Token đăng nhập và ngôn ngữ được lưu trong `localStorage` của trình duyệt. Mọi lệnh đọc/ghi đều bọc `try/catch` vì cửa sổ ẩn danh hoặc trình duyệt chặn dữ liệu trang có thể làm `localStorage` báo lỗi.

#### 4.7. Màn Community (`src/app/(tabs)/community.tsx`)

- `useFocusEffect`: mỗi lần quay lại tab (ví dụ vừa đăng bài xong) thì tải lại danh sách
- **Optimistic update**: bấm tim là đổi màu ngay, gọi API sau; API lỗi thì trả lại như cũ và hiện thông báo. App vì vậy có cảm giác nhanh dù mạng chậm
- Follow một người thì đổi nút trên **mọi bài** của người đó
- Kéo xuống để tải lại (`RefreshControl`)
- Có đủ trạng thái: đang tải, lỗi (kèm nút Thử lại), danh sách trống

#### 4.8. Đa ngôn ngữ (`src/i18n/LanguageContext.tsx`)

Mọi chữ hiện trên màn hình nằm trong 2 bảng `en` và `vi`. Trong màn hình dùng `t.tenChu` thay vì viết chữ trực tiếp. `vi` có kiểu `typeof en` nên quên dịch chữ nào là TypeScript báo lỗi ngay.

Đã dịch: thanh tab, Đăng nhập, Đăng ký, Settings, Đổi mật khẩu, Community, Đăng bài. Màn Garden và AI thuộc phần việc người khác, khi làm thì thêm chữ vào 2 bảng này.

Thông báo lỗi do server trả về (ví dụ "Mật khẩu hiện tại chưa đúng.") hiện đang luôn là tiếng Việt.

---

### 5. Câu hỏi giảng viên có thể hỏi

**Vì sao Forum không gọi Identity để kiểm tra người dùng?**
Token JWT đã có chữ ký. Forum chỉ cần cùng khóa để kiểm tra chữ ký là tin được nội dung token. Nhờ vậy Identity có sập thì Forum vẫn chạy với những người đang đăng nhập.

**Vì sao mật khẩu không lưu dạng gốc?**
BCrypt băm một chiều, có salt ngẫu nhiên. Lộ database cũng không đọc được mật khẩu.

**Vì sao cần cả access token và refresh token?**
Access token sống ngắn (60 phút) nên bị lộ cũng ít nguy hiểm, và không thể thu hồi. Refresh token sống dài nhưng lưu trong database nên thu hồi được (đăng xuất, đổi mật khẩu).

**Huy hiệu Expert lấy từ đâu?**
Admin đổi role người dùng thành Expert (`PUT /api/admin/users/{id}/role` ở Identity). Lần đăng nhập sau, token của họ có role Expert, và bài họ đăng sẽ có huy hiệu.

**Chặn người khác xóa bài của mình thế nào?**
Server kiểm tra `post.AuthorId == id trong token` hoặc role Admin. App có ẩn nút xóa, nhưng kể cả ai gọi API trực tiếp vẫn bị `403`. Không bao giờ chỉ dựa vào việc ẩn nút trên giao diện.

### 6. Cập nhật: Trang cá nhân + Nhắn tin riêng (Community)

Ý tưởng của Nguyên Lê: bấm vào người đăng bài để xem uy tín (số follower, số bài, lượt thích) và nhắn tin hỏi mẹo chăm cây.

#### Người dùng thấy gì
- Bấm avatar/tên tác giả trên bài viết → **trang cá nhân**: Người theo dõi, Đang theo dõi, Bài viết, Lượt thích + nút **Theo dõi** và **Nhắn tin** + toàn bộ bài của người đó.
- Mỗi bài có nút **Nhắn tin** cạnh nút tim.
- Đầu màn Community có **icon tin nhắn** với chấm đỏ đếm tin chưa đọc → **hộp thư** → **khung chat**.
- Có tin nhắn mới → chuông Thông báo hiện "Tin nhắn mới từ …", bấm vào mở thẳng khung chat.

#### Backend (services/forum)
| API | Việc |
|---|---|
| `GET /api/forum/users/{id}` | Hồ sơ: tên, chuyên gia?, follower, following, số bài, tổng lượt thích |
| `GET /api/forum/posts?authorId={id}` | Chỉ bài của một người |
| `GET /api/forum/messages` | Hộp thư (mỗi người một dòng, mới nhất trước) |
| `GET /api/forum/messages/unread-count` | Số cho chấm đỏ |
| `GET /api/forum/messages/{id}` | Đoạn chat, mở ra là đánh dấu đã đọc |
| `POST /api/forum/messages/{id}` | Gửi tin (không tự nhắn mình: 400, người lạ: 404) |

- Bảng mới: `ForumUsers` (bản sao tên/role lấy từ token — **database-per-service**, Forum không đọc DB của Identity) và `DirectMessages`.
- Gửi tin → Forum **publish sự kiện `NotificationRequested` (type `message`) lên RabbitMQ** → Notification service lưu thông báo. Chỉ báo cho tin chưa đọc đầu tiên để không spam chuông. RabbitMQ chết thì chat vẫn chạy (chỉ ghi warning).
- App cập nhật chat bằng **polling 4 giây** (đơn giản, không cần WebSocket). Nếu giảng viên hỏi: có thể nâng cấp lên SignalR sau.

#### Chạy lần đầu sau khi cập nhật
```powershell
cd "services/forum/Forum.Api"
dotnet ef migrations add AddProfilesAndMessages -o Data/Migrations
cd ../../..
./dev-setup.ps1        # đặt thêm mật khẩu RabbitMQ cho Forum
```
Rồi chạy lại backend như bình thường. Test nhanh bằng request 13–21 trong `Forum.Api.http`.

---

## Phần 2. Thân: Thời tiết, Chuỗi tưới cây, Thông báo (RabbitMQ), AI Chat

Tài liệu này giải thích code đã làm cho 4 phần việc của Thân, cách chạy, cách test, và từng file làm gì. Mục tiêu là đọc xong thì hiểu được code và tự trả lời được khi giảng viên hỏi.

---

### 1. Đã làm những gì

| Phần | Tính năng | Ở đâu |
|---|---|---|
| **Thời tiết** | Lấy thời tiết thật (nhiệt độ, độ ẩm, dự báo 3 ngày) từ Open-Meteo, không cần API key | `services/reminder` |
| | Cache 10 phút để không gọi Open-Meteo liên tục | `Reminder.Api/Services/WeatherService.cs` |
| | Phát hiện **nắng nóng** (≥ 35°C, đổi được trong cấu hình) và gửi thông báo | `Reminder.Api/Controllers/WeatherController.cs` |
| | Thẻ thời tiết trên màn Garden dùng dữ liệu thật, tự dịch EN/VI | app `src/app/(tabs)/index.tsx` |
| **Chuỗi tưới cây** (kiểu Duolingo) | Lưu mỗi ngày đã tưới vào database `garden_db` | `services/garden` |
| | Tính chuỗi hiện tại, chuỗi dài nhất, 7 chấm trong tuần, "sắp mất chuỗi" | `Garden.Api/Services/StreakCalculator.cs` |
| | Đạt mốc 3/7/14/30/60/100/200/365 ngày thì gửi thông báo | `Garden.Api/Controllers/GardenController.cs` |
| **Thông báo (RabbitMQ)** | Notification service nhận tin từ RabbitMQ, lưu `notification_db` | `services/notification` |
| | Garden và Reminder là bên **gửi** (publisher), Notification là bên **nhận** (consumer) | `*/Messaging/` |
| | Chuông trên màn Garden có số chưa đọc, màn Thông báo: đọc, đọc hết, xóa | app `src/app/notifications.tsx` |
| **AI chat** | AI Assistant service nhận câu hỏi, gọi Google Gemini (miễn phí) hoặc Claude, trả lời | `services/ai-assistant` |
| | 2 chế độ Care Plan / Feng Shui, giới hạn 10 câu/phút/người | `AiAssistant.Api` |
| | Màn AI trong app gọi service thật thay vì câu trả lời mẫu | app `src/app/(tabs)/ai.tsx` |

**Chưa làm (ngoài phạm vi):**
- Thông báo của máy bơm (phần của Nguyên Lê). Hợp đồng tin nhắn đã có sẵn loại `pump`, Nguyên Lê chỉ cần gửi thêm một tin cùng dạng (xem mục 4.4).
- Thông báo đẩy (push notification). Hiện thông báo nằm trong app, bấm chuông để xem.
- Vị trí thời tiết lấy theo GPS. Hiện mặc định TP. Hồ Chí Minh (API đã hỗ trợ `lat`/`lon`).
- Chuỗi tưới đang được ghi khi bấm **Water now** trên app (bơm đang là giả lập 3 giây, bơm thật là phần của Nguyên Lê).
- AI không nhớ cuộc trò chuyện sau khi đóng app (app gửi lại lịch sử mỗi lần hỏi).
- AI không chẩn đoán chắc chắn bệnh cây: khi cây có vấn đề, AI nêu 2–3 nguyên nhân có thể và cách kiểm tra, chỉ khuyên hỏi chuyên gia khi dấu hiệu nặng (quy tắc trong `ChatRules.cs`).

**Sửa vào file của người khác:** có, rất ít, đều là file app. Chi tiết từng thay đổi xem trong lịch sử commit trên GitHub. Toàn bộ phần backend là file mới trong thư mục service của Thân.

---

### 2. Cài đặt lần đầu

Làm sau khi đã chạy được Identity theo `README.md` ở thư mục gốc (Docker Desktop đã bật, đã có tài khoản `champ@test.com`).

#### 2.1. Build và chạy test (làm đầu tiên)

Ở thư mục gốc dự án:

```powershell
dotnet build TreeO.slnx
dotnet test services/garden/Garden.Tests
dotnet test services/reminder/Reminder.Tests
dotnet test services/notification/Notification.Tests
dotnet test services/ai-assistant/AiAssistant.Tests
```

Đúng khi: build `0 Error(s)`, mỗi lệnh test báo `Passed` và `Failed: 0`. Các test này **không cần** Docker, mạng hay API key vì chỉ kiểm tra hàm tính toán thuần.

Nếu `dotnet build` báo lỗi package, chạy `dotnet restore TreeO.slnx` rồi build lại.

#### 2.2. Cổng của các service

| Service | Cổng | Ghi chú |
|---|---|---|
| Identity | 5101 | của Tâm |
| Garden | **5103** | chuỗi tưới cây |
| Reminder | **5104** | thời tiết |
| Notification | **5105** | thông báo |
| AI Assistant | **5106** | AI chat |
| Forum | 5107 | của Tâm (xem lưu ý dưới) |

> **Lưu ý:** file mẫu của AI Assistant ban đầu dùng cổng 5107, trùng với Forum trong hướng dẫn của Tâm. Nên AI đổi sang **5106**. Trong file `launchSettings.json` của Forum trong zip là 5296, nếu Forum chạy sai cổng thì chạy `dotnet run --urls http://localhost:5107`.

#### 2.3. Tạo bảng cho Garden và Notification

Hai service này có database nên cần tạo migration **một lần** (giống Tâm làm cho Forum). Reminder và AI không dùng database.

```powershell
dotnet tool install --global dotnet-ef        # chỉ lần đầu, bỏ qua nếu đã có

cd services/garden/Garden.Api
dotnet ef migrations add InitialCreate -o Data/Migrations

cd ../../notification/Notification.Api
dotnet ef migrations add InitialCreate -o Data/Migrations
```

Khi service chạy, nó tự tạo bảng từ migration này (`MigrateAsync` trong `Program.cs`). Database `garden_db` và `notification_db` đã được tạo sẵn bởi `infra/postgres/init.sql`.

#### 2.4. Khai báo mật khẩu (user-secrets)

Mật khẩu **không nằm trong code**. Thay `MAT_KHAU_POSTGRES` và `MAT_KHAU_RABBITMQ` bằng giá trị trong `infra/.env`.

```powershell
# Garden
cd services/garden/Garden.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=garden_db;Username=treeo;Password=MAT_KHAU_POSTGRES"
dotnet user-secrets set "RabbitMq:Password" "MAT_KHAU_RABBITMQ"

# Notification
cd ../../notification/Notification.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=notification_db;Username=treeo;Password=MAT_KHAU_POSTGRES"
dotnet user-secrets set "RabbitMq:Password" "MAT_KHAU_RABBITMQ"

# Reminder (chỉ cần RabbitMQ)
cd ../../reminder/Reminder.Api
dotnet user-secrets set "RabbitMq:Password" "MAT_KHAU_RABBITMQ"
```

**Không** sửa mật khẩu trong `appsettings.Development.json`, để nguyên chữ mẫu `DOI_THANH_POSTGRES_PASSWORD_TRONG_ENV`.

#### 2.5. API key cho AI (Google Gemini, có gói miễn phí)

AI Assistant mặc định gọi **Google Gemini** (`Ai:Provider` = `gemini`). Tạo key miễn phí ở aistudio.google.com (đăng nhập tài khoản Google, bấm **Get API key**, không cần thẻ):

```powershell
cd services/ai-assistant/AiAssistant.Api
dotnet user-secrets set "Gemini:ApiKey" "AIza..."
```

Rồi **tắt AI (`Ctrl + C`) và chạy lại `dotnet run`** (service chỉ đọc key lúc khởi động).

- Key **chỉ nằm trên máy**, không commit lên GitHub, không để vào `appsettings`, không gửi trong chat.
- Chưa đặt key thì AI trả `503` với câu "The AI service isn't set up yet". Các tính năng còn lại không bị ảnh hưởng.
- Báo "model wasn't found" (`404`): Google đã đổi tên model. Xem danh sách model dùng được với key của bạn rồi sửa `Gemini:Model` trong `appsettings.json`:
  ```powershell
  curl.exe -H "x-goog-api-key: AIza..." "https://generativelanguage.googleapis.com/v1beta/models"
  ```
  Chọn tên model có `generateContent` và dạng "flash" (bỏ chữ `models/` ở đầu).
- Báo "Can't reach the AI service right now" và terminal AI ghi `canceled due to the configured HttpClient.Timeout of 60 seconds`: model đó **treo** với key của bạn (đã gặp với `gemini-3.7-flash` và `gemini-3.8-flash`, trong khi `gemini-3.5-flash`, `gemini-3.6-flash`, `gemini-3.5-flash-lite` trả lời trong 1 đến 3 giây). Cách thử từng model bằng `curl.exe` với giới hạn 15 giây: gửi `{"contents":[{"parts":[{"text":"Say hi"}]}]}` đến `.../v1beta/models/<tên>:generateContent`; model nào trả `HTTP 200` nhanh thì dùng. Mặc định hiện tại là `gemini-3.6-flash`.
- Gói miễn phí có giới hạn số câu mỗi phút/ngày; quá hạn mức thì báo "busy or the free quota is used up". Cùng với giới hạn `Ai:RequestsPerMinute` (mặc định 10) của mình.
- Muốn dùng Claude thay Gemini: đặt `"Ai:Provider": "anthropic"` trong `appsettings.json` và `dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-..."` (API này tính tiền).

#### 2.6. Cập nhật app

App chạy trên trình duyệt cùng máy, mặc định gọi `http://localhost:<cổng>` nên không cần cấu hình thêm. `tools\start-app.cmd` tự đặt `frontend/mobile/.env` về `localhost`.

---

### 3. Cách mở và chạy ứng dụng

#### Mỗi lần làm việc cần chạy

Cách nhanh: nhấp đúp `tools\start-app.cmd` (chạy Docker, mọi service và app). Muốn chạy tay thì mở các terminal trong VS Code (dấu `+` ở khung terminal), mỗi cái chạy một việc:

| # | Việc | Lệnh |
|---|---|---|
| 1 | Docker | Mở Docker Desktop, chờ **Engine running**, rồi `cd infra` → `docker compose up -d` |
| 2 | Identity | `cd services/identity/Identity.Api` → `dotnet run` |
| 3 | Notification | `cd services/notification/Notification.Api` → `dotnet run` |
| 4 | Garden | `cd services/garden/Garden.Api` → `dotnet run` |
| 5 | Reminder | `cd services/reminder/Reminder.Api` → `dotnet run` |
| 6 | AI | `cd services/ai-assistant/AiAssistant.Api` → `dotnet run` |
| 7 | App | `cd frontend/mobile` → `npm install` (lần đầu) → `npx expo start --web` |

(Cần thêm Forum của Tâm nếu muốn dùng tab Community.)

Mỗi service chạy thành công khi thấy `Now listening on: http://localhost:<cổng>`. Mở `http://localhost:<cổng>/health` trên trình duyệt phải ra `{"status":"ok",...}`.

**Notification phải chạy trước hoặc cùng lúc** với Garden/Reminder, nhưng không bắt buộc: RabbitMQ giữ tin trong hàng đợi `notification.requests` cho đến khi Notification chạy (miễn là hàng đợi đã được tạo, tức là Notification đã chạy ít nhất một lần).

#### Mở app

- Mở `http://localhost:8081` trên trình duyệt.
- Đăng nhập bằng `champ@test.com` / `12345678` (hoặc tài khoản bạn đã đăng ký).

---

### 4. Test

#### 4.1. Bằng file `.http` (REST Client)

Mỗi service có file `.http` riêng, mở file rồi bấm **Send Request** từng request từ trên xuống.

**Reminder** (`services/reminder/Reminder.Api/Reminder.Api.http`, cần Internet):

| Request | Kết quả đúng | Chứng minh điều gì |
|---|---|---|
| 1. `/health` | `200` | Service đang chạy |
| 3. Thời tiết mặc định | `200`, có `current`, `forecast` 3 ngày, `heatwave` | Gọi được Open-Meteo |
| 4. Thời tiết Hà Nội | `200`, `locationName` là Ha Noi | Nhận tọa độ từ người gọi |
| 5. Tọa độ sai | `400` | Kiểm tra dữ liệu đầu vào |
| 6. Không gửi token | `401` | **Bảo mật** |

**Garden** (`Garden.Api.http`):

| Request | Kết quả đúng | Chứng minh điều gì |
|---|---|---|
| Xem chuỗi lúc đầu | `200`, `current: 0`, `week` có 7 ngày | Người mới chưa có chuỗi |
| Ghi nhận tưới | `200`, `current: 1`, `firstTimeToday: true` | Lưu vào database |
| Ghi nhận tưới lần 2 cùng ngày | `current` vẫn là 1, `firstTimeToday: false` | Tưới nhiều lần/ngày chỉ tính 1 ngày |
| Không gửi token | `401` | **Bảo mật** |

**Notification** (`Notification.Api.http`): xem danh sách (`200`), đánh dấu đọc hết (`204`, danh sách lại có `unreadCount: 0`), không gửi token (`401`), đánh dấu id không tồn tại (`404`).

**AI** (`AiAssistant.Api.http`): chat Care Plan (`200` có `reply`, hoặc `503` nếu chưa đặt key), mode sai (`400`), tin cuối không phải của user (`400`), không gửi token (`401`).

#### 4.2. Test RabbitMQ (luồng thông báo từ đầu đến cuối)

**Cách 1: gửi tay bằng trang quản lý RabbitMQ** (không cần chờ nhiều ngày)

1. Lấy `id` của bạn: chạy request `/api/auth/me` trong `Identity.Api.http` (trường `id`).
2. Mở `http://localhost:15672`, đăng nhập bằng `RABBITMQ_USER` / `RABBITMQ_PASSWORD` trong `infra/.env`.
3. Tab **Exchanges** → bấm `treeo.events` → mục **Publish message**:
   - **Routing key:** `notification.test`
   - **Payload:**
     ```json
     {"userId":"<id-của-bạn>","type":"pump","title":"Pump finished","body":"Soil is now 65%","dedupKey":"demo-1"}
     ```
   - Bấm **Publish message**. Hiện "Message published".
4. Trên app, bấm chuông (hoặc gọi `GET /api/notifications`): thấy thông báo "Pump finished".
5. Publish lại **cùng** `dedupKey` → vẫn chỉ có **1** thông báo (chống trùng).

(`treeo.events` chỉ xuất hiện sau khi Notification đã chạy ít nhất một lần.)

**Cách 2: thông báo nắng nóng thật**

1. Trong `Reminder.Api/appsettings.json` đổi `Weather:HeatwaveThresholdC` thành `20`, chạy lại Reminder.
2. Mở app (hoặc gọi `GET /api/weather`).
3. Thẻ thời tiết hiện dòng **Heatwave tomorrow**, và sau vài giây chuông có thông báo "Heatwave tomorrow". Gọi thêm lần nữa không tạo thêm thông báo.
4. Test xong nhớ đổi ngưỡng về `35`.

**Cách 3: mốc chuỗi 3 ngày**

Chuỗi cần 3 ngày liên tiếp. Để không phải chờ, chèn 2 ngày trước vào database (thay `<id>` bằng id của bạn, dùng Docker):

```powershell
docker exec -it treeo-postgres psql -U treeo -d garden_db
```

Khi hiện dấu nhắc `garden_db=#`, dán câu SQL này (một dòng), Enter, rồi gõ `\q` để thoát:

```sql
INSERT INTO "WateringDays" ("UserId","Date","Count","LastWateredAtUtc") VALUES ('<id>', CURRENT_DATE - 2, 1, now()), ('<id>', CURRENT_DATE - 1, 1, now());
```

Rồi bấm **Water now** trên app: chuỗi thành 3, thông báo "3-day care streak!" xuất hiện ở chuông. (Ngày trong bảng là ngày theo giờ Việt Nam, nên nếu máy chạy Postgres đang ở múi giờ UTC và đang gần nửa đêm thì có thể lệch 1 ngày; khi đó đổi `CURRENT_DATE` cho đúng ngày Việt Nam.)

**Kiểm tra RabbitMQ không làm hỏng API:** tắt container RabbitMQ (`docker stop treeo-rabbitmq`), gọi `GET /api/weather` hoặc bấm tưới. API vẫn trả kết quả bình thường (chỉ không có thông báo). Bật lại bằng `docker start treeo-rabbitmq`.

#### 4.3. Trên app

1. Đăng nhập → màn Garden: thẻ thời tiết hiện nhiệt độ, tình trạng và độ ẩm thật (lúc đầu "Loading weather…").
2. Tắt Reminder rồi mở lại app: thẻ hiện "Weather isn't available right now." chứ app không sập.
3. Bấm **Water now** → sau 3 giây có toast; dòng chuỗi chuyển thành "1-Day Care Streak", chấm của hôm nay thành dấu tick xanh.
4. Bấm **Water now** lần nữa → chuỗi vẫn là 1.
5. Chèn dữ liệu theo "Cách 3" → bấm tưới → toast có thêm dòng "Streak milestone!", chuông hiện số đỏ.
6. Bấm chuông → màn Notifications: thông báo chưa đọc có chấm xanh. Bấm vào thì mờ đi, "Mark all as read" đọc hết, dấu × để xóa.
7. Settings → VI: thẻ thời tiết, chuỗi, thông báo, màn AI đều chuyển tiếng Việt (nội dung thông báo nắng nóng/chuỗi cũng được dịch).
8. Tab AI: gõ câu hỏi → hiện "TreeO AI is thinking…" rồi câu trả lời. Đổi sang Feng Shui thì cuộc trò chuyện được làm mới. Chưa đặt API key thì thấy lỗi màu đỏ trong khung chat.

---

### 5. Code hoạt động thế nào

#### 5.1. Luồng tổng quát

```
App ──(JWT)──> Reminder  ──┐
App ──(JWT)──> Garden    ──┼─ publish NotificationRequested ─> RabbitMQ (exchange treeo.events)
                           │                                        │ routing key "notification.<type>"
                           │                                        ▼
                           │                              queue notification.requests
                           │                                        │
App <─(JWT)── Notification <────── consumer đọc, kiểm tra, lưu notification_db
App ──(JWT)──> AI Assistant ──> API của Google Gemini (hoặc Anthropic)
```

Mỗi service **tự kiểm tra JWT** bằng cùng `Jwt:Issuer/Audience/Key` với Identity (cùng cách Forum của Tâm làm), nên `Jwt` của các service mới phải **giống hệt** Identity.

#### 5.2. Hợp đồng tin nhắn (`shared/TreeO.Contracts/Events/NotificationRequested.cs`)

Một file dùng chung cho cả bên gửi và bên nhận, để không gõ sai tên exchange/queue/routing key. `NotificationRequested` gồm: người nhận (`UserId`), loại (`Type`), tiêu đề/nội dung tiếng Anh dự phòng, tham số `Data` (vd `maxTemp`), khóa chống trùng `DedupKey`, thời điểm.

Loại `heatwave`, `streak` được app dịch sang EN/VI bằng `Data` (`src/i18n/notificationText.ts`). Loại lạ (vd `pump`) thì app hiện thẳng `Title`/`Body` do bên gửi đặt, nên Nguyên Lê chỉ việc gửi thêm tin `type: "pump"` mà không cần sửa Notification.

#### 5.3. Reminder: thời tiết

- `OpenMeteoClient`: gọi `api.open-meteo.com/v1/forecast` lấy thời tiết hiện tại và dự báo theo ngày.
- `WeatherInterpreter` (hàm thuần, có test): đổi mã thời tiết WMO của Open-Meteo thành nhãn ngắn (`clear`, `rain`...), tính nắng nóng (`maxC ≥ ngưỡng`), bỏ qua ngày thiếu dữ liệu, báo lỗi nếu thiếu trường bắt buộc.
- `WeatherService`: cache `IMemoryCache` theo vị trí (làm tròn tọa độ) 10 phút.
- `WeatherController`: kiểm tra tọa độ (`400` nếu sai), Open-Meteo lỗi thì trả `502` kèm thông báo dễ hiểu. Nếu ngày mai nắng nóng thì **gửi thông báo không chờ** (fire-and-forget) để RabbitMQ chậm không làm chậm API. Khóa chống trùng `heatwave:{user}:{ngày mai}` nên mỗi người chỉ nhận 1 thông báo cho mỗi ngày nắng nóng.

#### 5.4. Garden: chuỗi tưới cây

- Bảng `WateringDays`: khóa chính 2 cột (`UserId`, `Date`), nên một người chỉ có tối đa 1 dòng mỗi ngày, tưới nhiều lần chỉ tăng `Count`.
- `StreakCalculator.Compute` (hàm thuần, có test) tính chuỗi dựa trên **giờ Việt Nam (UTC+7)**: chuỗi = số ngày liên tiếp kết thúc hôm nay, **hoặc hôm qua** nếu hôm nay chưa tưới (còn thời hạn đến hết ngày, giống Duolingo). Quá ngày đó mà chưa tưới thì chuỗi về 0. `AtRisk` = có chuỗi nhưng hôm nay chưa tưới.
- Hai request tưới cùng lúc: nếu cùng lúc cả hai thấy "hôm nay chưa có dòng" thì một cái bị lỗi trùng khóa, code bắt lỗi đó và coi là lần tưới thêm (không văng 500).
- Chỉ ở **lần tưới đầu tiên của ngày** và đúng mốc mới gửi thông báo, khóa chống trùng `streak:{user}:{ngày}`.

#### 5.5. Notification: nhận từ RabbitMQ

- `NotificationConsumer` là `BackgroundService` chạy cùng service: khai báo exchange (topic) `treeo.events`, queue `notification.requests`, nối bằng `notification.#`. Nếu chưa kết nối được RabbitMQ thì thử lại sau 5 giây, **không làm sập** service.
- **Ack thủ công**: chỉ báo "đã xử lý" sau khi lưu database xong. Lỗi tạm thời (database) thì `nack` và đưa tin lại hàng đợi; tin hỏng (JSON sai, thiếu `userId`/`title`) thì bỏ, nếu cứ đưa lại sẽ lặp vô hạn.
- `NotificationMessageParser` (hàm thuần, có test): đọc JSON, kiểm tra, cắt ngắn cho vừa độ dài cột database.
- `NotificationIngestor`: lưu, **bỏ qua nếu `DedupKey` đã có** (có unique index trong database; đua nhau thì bắt lỗi trùng khóa).
- `NotificationsController`: mọi API đều lọc theo `UserId` lấy từ token, nên người này không đọc/xóa được thông báo người khác (đánh dấu id của người khác ra `404`).

#### 5.6. AI Assistant

- `ChatController` (`POST /api/ai/chat`, cần đăng nhập, có rate limit): kiểm tra yêu cầu bằng `ChatRules.Validate` (chế độ hợp lệ, vai trò `user`/`assistant`, mỗi tin ≤ 1000 ký tự, tin cuối là của user), cắt lịch sử còn 20 tin gần nhất, ghép các tin liên tiếp cùng vai trò (API của AI yêu cầu xen kẽ), tạo câu nhắc hệ thống theo chế độ và tên người dùng.
- `GeminiChatClient` (mặc định) và `AnthropicChatClient` cùng cài giao diện `IChatClient`, chọn bằng cấu hình `Ai:Provider`. Cả hai gọi REST bằng `HttpClient`; Gemini dùng vai trò `user`/`model`, hệ thống nhắc đặt ở `systemInstruction`. Lỗi từ AI được đổi thành câu tiếng Anh an toàn (`401` thành "rejected our API key", `429` thành "busy"...), **không** lộ nội dung lỗi gốc cho người dùng.
- API key nằm trong user-secrets, **không bao giờ gửi xuống app**: app chỉ gọi service của mình.
- Câu nhắc hệ thống yêu cầu AI không chẩn đoán bệnh cây, bám chủ đề cây, trả lời theo ngôn ngữ người hỏi.

#### 5.7. App

- `src/api/weather.ts`, `garden.ts`, `notifications.ts`, `ai.ts`: các hàm gọi API, dùng `authFetch` có sẵn nên tự gắn token và tự gia hạn token.
- `src/hooks/useGardenData.ts`: `useWeather`, `useStreak`, `useUnreadCount`, tải lại mỗi lần quay về màn Garden, lỗi thì lưu vào `error` chứ không làm sập màn hình.
- `src/components/StreakWeek.tsx`: 7 chấm của tuần.
- `src/app/notifications.tsx`: màn Thông báo. Đọc/xóa cập nhật giao diện ngay, nếu server báo lỗi thì tải lại để lấy trạng thái thật.
- Mọi chuỗi chữ mới đều có trong **cả** bảng `en` và `vi` của `LanguageContext.tsx` (`vi: typeof en` nên thiếu key là TypeScript báo lỗi).

---

### 6. Câu hỏi giảng viên có thể hỏi

**Vì sao dùng RabbitMQ thay vì Garden gọi thẳng Notification?**
Hai service không phụ thuộc nhau. Notification sập hoặc chưa chạy thì tin vẫn nằm trong hàng đợi, bật lại là nhận đủ. Thêm bên gửi mới (máy bơm của Nguyên Lê) chỉ cần gửi cùng dạng tin, không sửa Notification.

**Nếu RabbitMQ sập thì API thời tiết, tưới cây có sập theo không?**
Không. Publisher có giới hạn thời gian kết nối (3 giây) và gửi (5 giây), lỗi thì chỉ ghi log và trả `false`, không ném lỗi ra. Người dùng vẫn nhận thời tiết/chuỗi, chỉ không có thông báo lần đó.

**Vì sao cần `DedupKey`?**
RabbitMQ đảm bảo "ít nhất một lần", tức có thể giao một tin hai lần, và app có thể gọi API thời tiết nhiều lần trong ngày. Khóa chống trùng + unique index trong database đảm bảo mỗi sự kiện chỉ thành một thông báo.

**Ack thủ công là gì, vì sao dùng?**
Nếu để RabbitMQ tự ack ngay khi giao tin, mà database lỗi giữa chừng thì tin mất. Ack thủ công chỉ báo đã xong sau khi lưu thành công; lỗi tạm thì đưa tin lại hàng đợi.

**Vì sao tin hỏng thì bỏ chứ không đưa lại hàng đợi?**
Tin JSON sai sẽ luôn sai, đưa lại chỉ lặp vô hạn. Chỉ lỗi tạm thời (database) mới đáng thử lại.

**Chuỗi tưới tính theo giờ nào, và "mất chuỗi" khi nào?**
Giờ Việt Nam (UTC+7, cấu hình `Streak:UtcOffsetHours`). Hôm qua có tưới mà hôm nay chưa thì chuỗi còn giữ đến hết ngày (app nhắc "Water today to keep your streak"). Qua hết ngày mà chưa tưới thì về 0.

**Vì sao cache thời tiết 10 phút?**
Thời tiết không đổi từng giây, nên nhiều người dùng chung một vị trí chỉ gọi Open-Meteo một lần, nhanh hơn và không vượt giới hạn của dịch vụ miễn phí.

**API key của AI bảo vệ thế nào?**
Chỉ nằm trên máy chủ (user-secrets), app không bao giờ thấy key. Mọi lời gọi cần JWT và bị giới hạn 10 câu/phút/người, tránh bị lạm dụng làm tốn tiền.

**AI có thể trả lời sai không?**
Có, đây là mô hình ngôn ngữ. Vì vậy câu nhắc hệ thống cấm chẩn đoán bệnh cây, và app có ghi chú "TreeO AI does not diagnose plant diseases". Phong thủy được nói rõ là truyền thống văn hóa, không phải khoa học.

**Test nào đã viết và kiểm tra gì?**
`Garden.Tests`: tính chuỗi (rỗng, liên tiếp, đứt chuỗi, hôm nay chưa tưới, múi giờ, mốc). `Reminder.Tests`: đọc dữ liệu Open-Meteo, nắng nóng, mã thời tiết, thiếu trường. `Notification.Tests`: đọc/kiểm tra/cắt ngắn tin RabbitMQ. `AiAssistant.Tests`: kiểm tra yêu cầu chat, cắt lịch sử, ghép tin, đọc phản hồi AI (cả Gemini và Claude). Đều là hàm thuần nên chạy không cần Docker hay mạng.

---

## Phần 3. Nguyên Lê: Cảm biến độ ẩm, Máy bơm, Thông báo bơm

Tài liệu này giải thích code của phần phần cứng và Sensor service: đã làm gì, cách chạy, cách test, từng file làm gì. Mục tiêu là đọc xong thì hiểu được code và tự trả lời được khi giảng viên hỏi.

---

### 1. Đã làm những gì

#### 1.1. Code cũ có vấn đề gì

| Chỗ | Vấn đề trong code cũ | Đã sửa thành |
|---|---|---|
| `Sensor.Api` | Chỉ `Console.WriteLine`, không lưu gì | Lưu vào `sensor_db` (3 bảng: thiết bị, mẫu độ ẩm, lần bơm) |
| `Sensor.Api` | Ai cũng gửi được dữ liệu giả | Mỗi thiết bị có **device key** riêng, gửi trong header `X-Device-Key` |
| `Sensor.Api` | App không lấy được dữ liệu | Có API cho app: danh sách thiết bị, lịch sử 24h, tưới ngay, bật/tắt tự tưới |
| `Sensor.Api` | `UseHttpsRedirection` trong khi ESP32 chỉ gửi HTTP | Bỏ, ESP32 gọi HTTP trong mạng LAN |
| `Sensor.Api` | Chữ tiếng Việt có dấu trong code, còn file mẫu `WeatherForecast` | Code toàn tiếng Anh, đã xóa file mẫu |
| Firmware | **Mật khẩu Wi-Fi nằm trong code và đã lên GitHub** | Chuyển ra `include/config.h`, file này bị `.gitignore` chặn |
| Firmware | `delay(5000)` chặn cả vòng lặp: bơm có thể chạy quá 5 giây | Vòng lặp không chặn (`millis()`), bơm luôn được kiểm tra |
| Firmware | Bật bơm khi < 30%, tắt ngay khi ≥ 30%: **bơm bật tắt liên tục** quanh mốc 30 | Có khoảng đệm (hysteresis): bật dưới 30%, tắt khi tới 60% |
| Firmware | Không giới hạn thời gian bơm (cảm biến hỏng là bơm chạy mãi, tràn nước) | Tối đa 8 giây/lần tự tưới, nghỉ 1 phút giữa 2 lần, dừng cứng ở 85% |
| Firmware | Mất Wi-Fi lúc khởi động là kẹt mãi trong `while` | Tự kết nối lại mỗi 10 giây, vẫn tưới bình thường khi không có mạng |
| Firmware | Đọc ADC 1 lần nên số nhảy lung tung | Lấy trung bình 10 lần đọc rồi làm mượt |
| Firmware | Không nghe lệnh từ server | Đọc phản hồi: ngưỡng độ ẩm, bật/tắt tự tưới, lệnh "Tưới ngay" |
| App | Độ ẩm 42%, biểu đồ, nhật ký, thẻ IoT đều là **dữ liệu mẫu**; nút Water now chỉ giả lập | Tất cả lấy từ Sensor service. Chưa ghép cảm biến thì vẫn hiện dữ liệu mẫu để demo được |

#### 1.2. Tính năng mới

| Tính năng | Ở đâu |
|---|---|
| Lưu độ ẩm, nhưng **không lưu mọi mẫu 5 giây**: chỉ lưu mỗi 60 giây, hoặc khi độ ẩm đổi ≥ 3%, hoặc khi bơm bật/tắt. Giảm khoảng 17.000 dòng/ngày xuống khoảng 1.500 mà không mất thông tin | `Services/ReadingPolicy.cs` → `ShouldStore` |
| Tự xóa dữ liệu cũ hơn 30 ngày (chạy nền mỗi giờ) | `Services/ReadingCleanupService.cs` |
| Ghi lại từng lần bơm (tự động hay bấm từ app, độ ẩm trước/sau, bao nhiêu giây) | bảng `PumpRuns` |
| Nút **Water now** trên app bơm thật: app gửi lệnh, ESP32 nhận lệnh ở lần gửi kế tiếp (≤ 5 giây), app chờ tới khi bơm xong rồi mới báo và ghi vào chuỗi tưới | `DevicesController.Water` + `hooks/useSensorData.ts` |
| Bật/tắt **Auto-watering** trên app → ESP32 làm theo trong ≤ 5 giây | `PATCH /api/sensors/devices/{id}` |
| Biểu đồ 24h thật (trung bình theo giờ) + vạch đánh dấu lúc bơm chạy | `Services/HistoryBuilder.cs` |
| **Thông báo bơm** qua RabbitMQ (Thân đã chuẩn bị sẵn loại `pump`) | `Services/ReadingIngestor.cs` |
| Thông báo **"Cây đang khát nước"** khi đất khô mà đang tắt tự tưới (tối đa 1 lần/6 giờ) | loại `soil_dry` |
| Thông báo **"Kiểm tra bình nước"**: bơm chạy nhưng độ ẩm không tăng → có thể hết nước | loại `water_tank` |
| Thiết bị online/offline (không gửi dữ liệu quá 30 giây là offline) | `ReadingPolicy.IsOnline` |
| Màn **ghép thiết bị** trong app: nhập Device ID + Device key, đổi tên cây, bỏ ghép | `app/pair-device.tsx` |
| **Simulator** giả lập ESP32 để test và demo không cần phần cứng | `tools/sensor-simulator` |
| 46 test: unit test cho các hàm logic + 11 test chạy cả luồng `ReadingIngestor` trên database giả (InMemory) | `services/sensor/Sensor.Tests` |

#### 1.3. Sửa lỗi logic lần 2 (11/11)

| Lỗi | Hậu quả | Đã sửa |
|---|---|---|
| **Chưa có migration** cho `sensor_db` | Service tắt ngay khi chạy (`No migrations found`), container Docker sập, CI đỏ | Đã thêm `Data/Migrations/…_InitialCreate` (3 bảng). **Không cần chạy `dotnet ef migrations add` nữa** |
| Thiết bị mất điện / mất mạng **giữa lúc bơm** | Lần bơm mở mãi; app hiện "đang bơm" mãi; khi có mạng lại thì báo "đã tưới 600 giây" | Thiết bị offline quay lại: đóng lần bơm cũ, không gửi thông báo sai. App chỉ hiện `pumpOn` khi thiết bị online |
| Bấm **Water now** lúc bơm đang tự chạy | Server giao lệnh, ESP32 bỏ qua (đang bơm) → lệnh mất, app chờ tới timeout | Lệnh được **giữ lại**, giao ngay sau khi bơm dừng (nếu còn trong 60 giây) |
| Bấm **Water now** khi đất ≥ 85% | ESP32 từ chối (dừng cứng 85%) → app chờ tới timeout | Server trả `409` "đất đã đủ ẩm" ngay; ESP32/simulator cũng kiểm tra lại |
| Bấm **Water now** 2 lần | Lệnh thứ 2 ghi đè lệnh thứ nhất | Lần 2 trả về lệnh đang chờ, không tạo lệnh mới |
| Báo **"Kiểm tra bình nước"** ngay lúc bơm tắt | Cảm biến thật chậm (nước cần thời gian ngấm, firmware làm mượt số đo) → báo sai gần như mỗi lần tưới | Kiểm tra **45 giây sau** khi bơm tắt. Thông báo "Plant watered" luôn được gửi |
| Bình hết nước + tự tưới bật | Cứ ~70 giây lại 1 thông báo "Plant watered" (sai) và 1 "Kiểm tra bình nước" | Chỉ báo bình nước **1 lần** mỗi đợt; không báo "Plant watered" cho lần tự tưới khi bình đang hết; tự xóa cờ khi đất ẩm lên lại |
| Lần tự tưới ngay sau 1 lệnh tay | Có thể bị ghi nhầm là `manual` | 1 lệnh = 1 lần bơm tay |
| Biểu đồ 24h | Vạch bơm có thể nằm ngoài biểu đồ (lệch tới 59 phút) | Lịch sử bơm và biểu đồ dùng cùng khung giờ |
| IP thiết bị qua Gateway | Hiện IP của Gateway | Lấy IP thật từ `X-Forwarded-For` |
| Bỏ ghép thiết bị | Chủ mới thừa hưởng cài đặt tự tưới của chủ cũ | Đặt lại mặc định |

Cấu hình mới trong `appsettings.json` → `Sensor`: `HardStopPercent` (85, phải giống firmware) và `TankCheckDelaySeconds` (45, phải nhỏ hơn 60 giây nghỉ của firmware). Firmware lên bản `1.1.1`.

**Chưa làm (ngoài phạm vi lần này):**
- **Google Sheets:** các nút "Sync to Sheets", "Open sheet", "Export data" vẫn chưa có chức năng.
- Lần **tự tưới** của ESP32 chưa được tính vào chuỗi tưới (streak). Chỉ lần bấm Water now trên app được tính, vì Garden service cần token của người dùng.
- Mỗi tài khoản hiện chỉ hiện **1 thiết bị** trên màn Garden (backend đã hỗ trợ nhiều thiết bị).

---

### 2. Cài đặt lần đầu

Làm sau khi đã chạy được Identity theo `README.md` (Docker Desktop đã bật, đã có tài khoản `champ@test.com`).

#### 2.1. Build và chạy test (làm đầu tiên)

Ở thư mục gốc dự án:

```powershell
dotnet build TreeO.slnx
dotnet test services/sensor/Sensor.Tests
```

Đúng khi: build `0 Error(s)`, test báo `Passed` và `Failed: 0`. Test **không cần** Docker hay mạng vì chỉ kiểm tra các hàm logic thuần.

#### 2.2. Khai báo mật khẩu (user-secrets)

Thay `MAT_KHAU_POSTGRES` và `MAT_KHAU_RABBITMQ` bằng giá trị trong `infra/.env`:

```powershell
cd services/sensor/Sensor.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=sensor_db;Username=treeo;Password=MAT_KHAU_POSTGRES"
dotnet user-secrets set "RabbitMq:Password" "MAT_KHAU_RABBITMQ"
```

Database `sensor_db` đã được tạo sẵn bởi `infra/postgres/init.sql`.

#### 2.3. Tạo bảng (migration)

Migration đã có sẵn trong `Data/Migrations`. Lúc `dotnet run`, service tự tạo 3 bảng `Devices`, `Readings`, `PumpRuns`. **Không** chạy `dotnet ef migrations add InitialCreate` nữa (sẽ bị trùng).

Kiểm tra migration khớp với Models (giống bước CI):

```powershell
cd services/sensor/Sensor.Api
dotnet ef migrations has-pending-model-changes
```

Đúng khi báo `No changes have been made to the model since the last migration`. Nếu máy nào đã tự tạo migration Sensor trước đây: xóa migration cũ của mình, giữ bản trong repo, rồi xóa bảng cũ bằng `docker exec -it treeo-postgres psql -U treeo -d postgres -c "DROP DATABASE sensor_db WITH (FORCE);" -c "CREATE DATABASE sensor_db;"` (mất dữ liệu cảm biến thử).

#### 2.4. Chạy

```powershell
dotnet run
```

Thành công khi thấy `Now listening on: http://0.0.0.0:5182`. Service nghe ở `0.0.0.0` (không phải `localhost`) để ESP32 trong cùng mạng Wi-Fi gọi được.

> **Windows Firewall:** lần đầu chạy, Windows có thể hỏi cho phép mạng. Chọn **Private networks → Allow**. Không thì ESP32 không gọi tới được.

#### 2.5. Cập nhật app

Không cần cấu hình thêm: app chạy trên trình duyệt cùng máy và mặc định dùng `http://localhost:5182`.

---

### 3. Test

#### 3.1. Test API bằng file `.http`

Mở `services/sensor/Sensor.Api/Sensor.Api.http`, bấm **Send Request** lần lượt từ 0 đến 20 (cần Identity chạy ở 5101):

| Request | Kết quả đúng |
|---|---|
| 0. Health | `200` |
| 1. Thiết bị gửi độ ẩm | `200`, có `pumpSeconds`, `autoWatering`, `dryThreshold`, `wetThreshold` |
| 2. Gửi với key sai | `401` |
| 3. Đăng nhập | `200` |
| 4. Ghép thiết bị | `200` |
| 5. Danh sách thiết bị | `200`, `online: true` (nếu gửi request 1 trong 30 giây gần đây) |
| 6. Tưới ngay | `202` (`409` nếu thiết bị offline, gửi lại request 1 rồi thử lại) |
| 7. Thiết bị gửi tiếp | `pumpSeconds: 5` (đã nhận lệnh) |
| 8, 9. Bơm bật rồi tắt | `200`. Sau request 9 có thông báo "Plant watered" trong app |
| 10. Lịch sử 24h | 24 điểm + danh sách lần bơm |
| 11. Hoạt động | lần bơm vừa rồi, `trigger: "manual"` |
| 12. Tắt tự tưới | `200`, `autoWatering: false` |
| 13. Tưới ngay | `202` |
| 14. Bấm lại lần 2 | `202`, "already waiting" (không tạo lệnh thứ 2) |
| 15. Thiết bị báo đang bơm | `pumpSeconds: 0` (lệnh được giữ lại) |
| 16. Thiết bị báo bơm đã tắt | `pumpSeconds: 5` (lệnh được giao bây giờ) |
| 17. Thiết bị báo đất 90% | `200` |
| 18. Tưới ngay khi đất 90% | `409`, "The soil is already wet" |
| 19. Không gửi token | `401` |
| 20. Bỏ ghép | `204` |

Request 13 đến 18 phải bấm liền nhau (trong 30 giây), nếu không thiết bị bị coi là offline và request 13 trả `409`. Khi đó bấm lại request 1 rồi làm tiếp.

#### 3.2. Test cả hệ thống bằng simulator (không cần ESP32)

Bật: Docker, Identity (5101), Garden (5103), Notification (5105), Sensor (5182), rồi:

```powershell
cd tools/sensor-simulator
node simulator.mjs --start 33 --dry-rate 10
```

Trong app: **Settings → IoT device → Pair device**, nhập:
- Device ID: `TREEO_SIM_01`
- Device key: `sim-key-change-me-0123456789`

Những gì phải thấy:
1. Màn Garden: độ ẩm thật, "updated 3s ago", thẻ Settings hiện **Online**.
2. Khoảng 20 giây sau độ ẩm xuống dưới 30% → simulator in `Pump ON (auto)`, vài giây sau `Pump OFF`. Chuông có thông báo **Plant watered**.
3. Bấm **Water now** → nút đổi thành "Watering…", khoảng 5 đến 10 giây sau báo "Watering completed — soil is now X%", chuỗi tưới +1.
4. Tắt **Auto-watering** → simulator in `auto=off` ở lần gửi kế tiếp. Đợi đất khô → thông báo **Your plant is thirsty**.
5. Tắt simulator (`Ctrl + C`), đợi 30 giây → app hiện **Offline**. Bấm Water now → báo cảm biến mất kết nối.
6. Chạy `node simulator.mjs --empty-tank --start 25` → bơm chạy nhưng độ ẩm không tăng → có **Plant watered**, rồi khoảng **45 giây** sau có **Check the water tank** (chỉ 1 lần, các lần tự tưới sau không báo thêm). Tắt simulator, chạy lại không có `--empty-tank` → lần tưới tiếp theo có **Plant watered** bình thường.
7. **Mất điện giữa lúc bơm:** chạy `node simulator.mjs --start 25 --dry-rate 10`, đợi thấy `Pump ON`, bấm `Ctrl + C` ngay. Đợi hơn 30 giây (app hiện **Offline**, nút không còn "đang bơm"). Chạy lại simulator → **không** có thông báo "watered for 600s", mục Hoạt động hiện lần bơm đó đã đóng.
8. **Water now khi đang tự tưới:** khi simulator in `Pump ON (auto)`, bấm **Water now** ngay → app báo đang bơm (`409`). Bấm khi đất đang ≥ 85% → app báo "The soil is already wet".

Biểu đồ 24h cần dữ liệu từ **ít nhất 2 giờ khác nhau** mới vẽ. Trước đó app hiện dòng "The chart appears once the sensor has reported for a while".

#### 3.3. Test với ESP32 thật

1. Copy `firmware/esp32-moisture/include/config.example.h` thành `include/config.h` (cùng thư mục).
2. Điền vào `config.h`:
   - `WIFI_SSID`, `WIFI_PASSWORD`: Wi-Fi **2.4 GHz** (ESP32 không bắt được 5 GHz).
   - `SERVER_URL`: `http://<IP-máy-tính>:5182`. Xem IP bằng `ipconfig` → **IPv4 Address**.
   - `DEVICE_ID`, `DEVICE_KEY`: tự đặt, key ít nhất 16 ký tự.
3. Upload bằng PlatformIO (lần đầu sẽ tự tải thư viện ArduinoJson). Mở Serial Monitor (115200).
4. Thấy `[HTTP] Sent 42% pump=off auto=on` là đã gửi được. Vào app ghép bằng đúng `DEVICE_ID` và `DEVICE_KEY`.

#### 3.4. Nạp firmware qua Wi-Fi (OTA, không cần dây USB)

Từ firmware `1.2.0`, ESP32 nhận firmware mới qua Wi-Fi. **Lần đầu vẫn phải nạp bằng USB** (bản cũ trong repo không có OTA).

1. Thêm vào `include/config.h` (xem `config.example.h`): `OTA_HOSTNAME` và `OTA_PASSWORD` (tự đặt).
2. Nạp 1 lần bằng USB như mục 3.3. Serial Monitor hiện `[OTA] Ready: upload to treeo-esp32.local or 192.168.x.x`.
3. Mở `platformio.ini`, mục `[env:esp32dev_ota]`, sửa `upload_port` thành IP vừa thấy (app cũng hiện IP ở Settings → IoT device).
4. Từ giờ, rút dây USB. Trong terminal ở `firmware/esp32-moisture`:
   ```powershell
   $env:TREEO_OTA_PASSWORD = "giong-OTA_PASSWORD-trong-config.h"
   pio run -e esp32dev_ota -t upload
   ```
   Hoặc chọn `env:esp32dev_ota` ở thanh dưới của PlatformIO rồi bấm Upload.

Máy tính và ESP32 phải cùng Wi-Fi. Windows Firewall hỏi thì chọn **Allow** (OTA dùng cổng 3232). Lúc nạp, bơm luôn được tắt trước.

> **Relay kích mức thấp (active low):** nếu bơm chạy ngay khi cắm điện và tắt khi "ON", đổi `RELAY_ON = LOW` và `RELAY_OFF = HIGH` đầu file `main.cpp`.

> **Mật khẩu Wi-Fi cũ đã lên GitHub** trong lịch sử commit. Nên đổi mật khẩu Wi-Fi đó.

---

### 4. Hệ thống chạy như thế nào

```
ESP32 / simulator                    Sensor.Api (5182)                         App
-----------------                    -----------------                         ---
mỗi 1 giây: đọc độ ẩm
tự bật/tắt bơm (chạy được cả khi mất mạng)
mỗi 5 giây ──POST /readings──────▶  kiểm tra X-Device-Key
            (moisture, pumpOn)       cập nhật giá trị "hiện tại" của thiết bị
                                     lưu mẫu nếu cần (ShouldStore)
                                     bơm vừa tắt? ──▶ RabbitMQ ──▶ Notification ──▶ chuông
          ◀── pumpSeconds, autoWatering, ngưỡng ──
                                                    ◀──GET /devices (mỗi 5 giây)── màn Garden
                                                    ◀──POST /devices/{id}/water─── bấm Water now
lần gửi kế tiếp nhận pumpSeconds = 5 → bơm 5 giây
                                                    app thấy pumpOn: true → false → báo xong,
                                                    gọi Garden ghi chuỗi tưới
```

**Vì sao server không "đẩy" lệnh xuống ESP32?** ESP32 nằm sau router Wi-Fi nhà, server không gọi vào được. Nên ESP32 hỏi định kỳ, và lệnh đi kèm trong câu trả lời (gọi là *polling*). Độ trễ tối đa 5 giây, chấp nhận được với việc tưới cây. Muốn tức thì thì dùng MQTT (RabbitMQ đã bật plugin MQTT ở cổng 1883), nhưng phức tạp hơn nhiều.

**Vì sao logic bơm nằm ở ESP32 chứ không ở server?** Mất Wi-Fi hoặc server tắt thì cây vẫn được tưới. Server chỉ gửi *cài đặt* (ngưỡng, bật/tắt tự tưới) và *lệnh* (tưới ngay).

**Vì sao thiết bị dùng device key chứ không dùng JWT?** ESP32 không có tài khoản người dùng và không đăng nhập được. Mỗi thiết bị có một key riêng, giống mật khẩu. Server chỉ lưu bản băm SHA-256 của key, so sánh bằng `FixedTimeEquals` để không lộ thông tin qua thời gian phản hồi.

**Ghép thiết bị:** thiết bị mới gửi dữ liệu lần đầu thì tự được đăng ký (chưa thuộc về ai). Người dùng nhập đúng ID + key trong app thì thiết bị thuộc về họ. Thiết bị đã thuộc về người khác thì báo `409`. Muốn bắt buộc phải ghép trong app trước rồi mới nhận dữ liệu: đặt `Sensor:AllowAutoRegister` = `false`.

---

### 5. Từng file làm gì

#### Backend `services/sensor/Sensor.Api`

| File | Làm gì |
|---|---|
| `Program.cs` | Đăng ký database, JWT (giống Garden), CORS, RabbitMQ, job dọn dữ liệu. Tự chạy migration khi khởi động. `/health` |
| `appsettings.json` → mục `Sensor` | Mọi con số: ngưỡng 30/60%, lưu mỗi 60 giây, offline sau 30 giây, giữ dữ liệu 30 ngày... Đổi ở đây, không cần sửa code |
| `Models/Device.cs` | 1 thiết bị: chủ sở hữu, giá trị hiện tại (độ ẩm, bơm, IP, Wi-Fi), cài đặt (tự tưới), lệnh đang chờ |
| `Models/SensorReading.cs` | 1 mẫu độ ẩm đã lưu |
| `Models/PumpRun.cs` | 1 lần bơm: bắt đầu, kết thúc, auto/manual, độ ẩm trước/sau |
| `Data/SensorDbContext.cs` | 3 bảng + index `(DeviceId, RecordedAtUtc)` để truy vấn lịch sử nhanh |
| `Controllers/SensorsController.cs` | API cho **thiết bị**: `POST /api/sensors/readings` |
| `Controllers/DevicesController.cs` | API cho **app** (cần đăng nhập): danh sách, ghép, đổi tên, bật/tắt tự tưới, bỏ ghép, lịch sử, hoạt động, tưới ngay |
| `Services/ReadingIngestor.cs` | Xử lý 1 lần gửi của thiết bị: kiểm tra key, lưu, mở/đóng lần bơm, giao lệnh, gửi thông báo |
| `Services/ReadingPolicy.cs` | **Mọi quyết định** dưới dạng hàm thuần (không database, không đồng hồ): có lưu không, online không, lệnh còn hạn không, auto hay manual, có báo khô không, có phải hết nước không |
| `Services/HistoryBuilder.cs` | Gom mẫu thành 24 điểm theo giờ cho biểu đồ |
| `Services/DeviceKeys.cs` | Băm và so sánh device key |
| `Services/ReadingCleanupService.cs` | Chạy nền mỗi giờ, xóa dữ liệu cũ bằng 1 câu `DELETE` (`ExecuteDeleteAsync`) |
| `Messaging/NotificationPublisher.cs` | Gửi tin RabbitMQ (cùng mẫu với Garden). RabbitMQ tắt thì chỉ ghi log, không làm hỏng việc nhận dữ liệu |
| `Data/Migrations/` | Migration tạo 3 bảng (đã có sẵn, không tạo lại) |
| `Sensor.Api.http` | 21 request để test |

#### API

| API | Ai gọi | Làm gì |
|---|---|---|
| `POST /api/sensors/readings` | ESP32 (header `X-Device-Key`) | Gửi độ ẩm, nhận lệnh + cài đặt |
| `GET /api/sensors/devices` | App | Thiết bị của tôi + giá trị hiện tại |
| `POST /api/sensors/devices` | App | Ghép thiết bị `{deviceId, deviceKey, name}` |
| `GET /api/sensors/devices/{id}` | App | 1 thiết bị |
| `PATCH /api/sensors/devices/{id}` | App | Đổi tên / bật tắt tự tưới |
| `DELETE /api/sensors/devices/{id}` | App | Bỏ ghép + xóa lịch sử |
| `GET /api/sensors/devices/{id}/history?hours=24` | App | Biểu đồ |
| `GET /api/sensors/devices/{id}/activity?limit=10` | App | Các lần bơm gần nhất |
| `POST /api/sensors/devices/{id}/water` | App | Tưới ngay `{seconds}` (1 đến 15 giây, mặc định 5) |

#### Firmware `firmware/esp32-moisture`

| File | Làm gì |
|---|---|
| `include/config.example.h` | Mẫu cấu hình. Copy thành `config.h` |
| `src/main.cpp` | Đọc cảm biến, logic bơm có giới hạn an toàn, kết nối Wi-Fi lại, gửi dữ liệu và làm theo phản hồi |
| `platformio.ini` | Thêm thư viện `ArduinoJson` |

#### App `frontend/mobile/src`

| File | Làm gì |
|---|---|
| `api/sensor.ts` | Các hàm gọi API Sensor |
| `hooks/useSensorData.ts` | `useDevices` (hỏi lại mỗi 5 giây khi đang mở màn hình), `useDeviceHistory`, `waterAndWait` |
| `app/pair-device.tsx` | Màn ghép / quản lý thiết bị |
| `app/(tabs)/index.tsx` | Màn Garden dùng dữ liệu thật |
| `app/(tabs)/settings.tsx` | Thẻ IoT dùng dữ liệu thật, bấm vào mở màn ghép |

#### Simulator `tools/sensor-simulator`

`simulator.mjs`: giả lập ESP32 với cùng luật bơm. Xem `README.md` trong thư mục đó.

---

### 6. Câu hỏi giảng viên có thể hỏi

**Sao không lưu tất cả dữ liệu 5 giây một lần?** 17.000 dòng/ngày/thiết bị, phần lớn trùng nhau. `ShouldStore` chỉ lưu khi có thông tin mới (đổi ≥ 3%, bơm bật/tắt) hoặc mỗi phút 1 lần. Giá trị "hiện tại" vẫn cập nhật mỗi 5 giây trên bảng `Devices`, nên app vẫn thấy số mới nhất.

**Hysteresis là gì?** Hai ngưỡng khác nhau để bật và tắt (30% và 60%). Nếu dùng chung một ngưỡng thì độ ẩm dao động quanh 30% sẽ làm bơm bật tắt liên tục, hỏng relay và bơm.

**Lỡ cảm biến hỏng, báo 0% mãi thì sao?** Mỗi lần tự tưới tối đa 8 giây, nghỉ ít nhất 1 phút. Nếu bơm chạy mà độ ẩm không tăng thì server gửi thông báo "kiểm tra bình nước".

**Vì sao tách `ReadingPolicy` thành hàm thuần?** Để viết unit test không cần database hay RabbitMQ. Thời gian `now` được truyền vào, nên test được các tình huống như "61 giây sau" mà không phải chờ.

**Microservices ở đâu trong phần này?** Sensor có database riêng (`sensor_db`), không đọc database của service khác. Nó biết người dùng là ai nhờ kiểm tra chữ ký JWT do Identity cấp, không cần gọi Identity. Nó báo cho Notification qua RabbitMQ (bất đồng bộ), nên Notification tắt thì Sensor vẫn chạy.

**Sao gửi thông báo không `await`?** ESP32 chỉ chờ phản hồi 2 giây. Nếu RabbitMQ chậm thì thiết bị sẽ bị timeout. Nên thông báo được gửi chạy nền, thiết bị nhận câu trả lời ngay.

---

### 7. Sửa vào file của người khác

| File | Thay đổi | Lý do |
|---|---|---|
| `shared/TreeO.Contracts/Events/NotificationRequested.cs` | Thêm 2 hằng `SoilDry`, `WaterTank` (không đổi gì cũ) | Loại thông báo mới |
| `frontend/mobile/src/api/config.ts` | Thêm `SENSOR_URL` | Địa chỉ Sensor service |
| `frontend/mobile/src/i18n/LanguageContext.tsx` | Thêm cụm key mới vào **cả** `en` và `vi` (không đổi key cũ) | Chữ cho phần cảm biến |
| `frontend/mobile/src/i18n/notificationText.ts` | Dịch thêm `pump`, `soil_dry`, `water_tank` | Thông báo hiện EN/VI |
| `frontend/mobile/src/app/notifications.tsx` | Thêm icon cho `soil_dry`, `water_tank` | |
| `frontend/mobile/src/app/_layout.tsx` | Thêm `<Stack.Screen name="pair-device" />` | Đăng ký màn mới |
| `frontend/mobile/src/components/MoistureChart.tsx` | Thêm props không bắt buộc (nhiều vạch bơm, ngưỡng, nhãn dịch được). Cách gọi cũ vẫn chạy | Biểu đồ dữ liệu thật |
| `frontend/mobile/src/app/(tabs)/index.tsx` | Thay dữ liệu mẫu bằng dữ liệu thật; **giữ nguyên** bố cục, thời tiết, chuỗi tưới, chuông của Thân | |
| `frontend/mobile/src/app/(tabs)/settings.tsx` | Thẻ IoT dùng dữ liệu thật | |
| `.gitignore` | Chặn `firmware/esp32-moisture/include/config.h` và `.pio/` | Không lộ mật khẩu Wi-Fi |

**Không sửa:** các service của Tâm và Thân, `infra/`, `README.md`.

