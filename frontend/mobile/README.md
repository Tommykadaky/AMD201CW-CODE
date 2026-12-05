# TreeO – Web app (React Native Web / Expo)

Giao diện code theo bản thiết kế **TreeO UI Mockups**: 4 tab Garden, AI, Community, Settings, cùng màn Đăng nhập / Đăng ký nối vào Identity service.

App chạy trên **trình duyệt web** (Expo + React Native Web), giao diện tự co giãn:
- Cửa sổ hẹp: thanh tab dưới cùng, bố cục 1 cột
- Màn hình rộng từ 900px: thanh menu bên trái, Garden thành dashboard 2 cột có biểu đồ 24 giờ (mockup *Web · Dashboard*)

Mốc 900px nằm ở `src/hooks/useIsWide.ts`.

## Cần cài trước

- **Node.js** bản LTS (kiểm tra: `node -v`)

## Chạy lần đầu

```powershell
cd frontend/mobile
npm install
```

## Mỗi lần chạy

Cách nhanh nhất: nhấp đúp **`tools/start-app.cmd`** ở thư mục gốc. Script tự bật Docker, các service và app web, rồi mở `http://localhost:8081`.

Hoặc chạy tay:
1. Bật backend trước (xem `README.md` ở thư mục gốc)
2. Chạy app:
   ```powershell
   cd frontend/mobile
   npx expo start --web
   ```
3. Mở `http://localhost:8081` trên trình duyệt

## Kết nối backend

Địa chỉ các service nằm trong `src/api/config.ts` (mặc định `localhost`). Có thể đặt trong `frontend/mobile/.env`, ví dụ trỏ hết qua API Gateway:
```
EXPO_PUBLIC_GATEWAY_URL=http://localhost:5100
```
Sửa `.env` xong phải tắt `npx expo start` rồi chạy lại.

Danh sách trang web được phép gọi API (CORS) nằm trong `appsettings.json` của từng service, mục `Cors:Origins`. Đã có sẵn `http://localhost:8081` (Expo web). Khi đưa web lên một địa chỉ khác thì thêm địa chỉ đó vào.

## Phần nào là thật, phần nào là dữ liệu mẫu

| Phần | Trạng thái |
|---|---|
| Đăng ký, đăng nhập, đăng xuất, đổi mật khẩu, tên + email trong Settings | **Thật**: gọi Identity service |
| Ghi nhớ đăng nhập, tự gia hạn token khi hết hạn | **Thật**: token lưu trong localStorage của trình duyệt |
| Đổi ngôn ngữ EN / VI (được lưu lại) | **Thật** (mọi màn trừ Garden và AI) |
| Community: xem bài, lọc chuyên gia / đang theo dõi, tim, theo dõi, đăng và xóa bài | **Thật**: gọi Forum service |
| Độ ẩm, nút tưới, thiết bị ESP32 | Dữ liệu mẫu, chờ **Sensor service** |
| Thời tiết, cảnh báo nắng nóng, streak | Dữ liệu mẫu, chờ **Reminder / Garden service** |
| Chat AI | Trả lời demo, chờ **AI Assistant service** |

Chỗ nào là dữ liệu mẫu đều có ghi chú ở đầu file trong `src/app/(tabs)/`.

## Cấu trúc thư mục

```
src/
├── app/                    # Mỗi file là một màn hình (Expo Router)
│   ├── _layout.tsx         # Nạp font, chặn màn hình khi chưa đăng nhập
│   ├── login.tsx
│   ├── register.tsx
│   └── (tabs)/
│       ├── _layout.tsx     # Thanh menu (trái khi màn rộng, dưới khi hẹp)
│       ├── index.tsx       # Garden (Home)
│       ├── ai.tsx
│       ├── community.tsx
│       └── settings.tsx
├── api/                    # Gọi backend (config.ts chứa địa chỉ API)
├── auth/                   # Lưu trạng thái đăng nhập + token
├── components/             # Icon, Card, Toggle, vòng độ ẩm, biểu đồ 24h...
├── hooks/                  # useIsWide: nhận biết màn hình rộng
├── i18n/                   # Chữ tiếng Anh / tiếng Việt
└── theme.ts                # Màu, font, bo góc lấy từ mockup
```

## Lệnh hữu ích

```powershell
npx tsc --noEmit                        # kiểm tra lỗi TypeScript
npx expo start --web -c                 # chạy lại và xóa cache khi app hiện lỗi lạ
npx expo export --platform web          # đóng gói thành web tĩnh trong thư mục dist/
```

Khi cài thêm thư viện, dùng `npx expo install <ten-thu-vien>` thay vì `npm install` để lấy đúng phiên bản hợp với Expo.
