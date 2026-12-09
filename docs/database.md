# Database Guide

Database mặc định là `BattleShipDb` trên SQL Server Express.

## Khởi tạo và chạy migration

Chạy lần lượt các script theo thứ tự số:

```powershell
sqlcmd -S .\SQLEXPRESS -E -I -i database\001_initial.sql
sqlcmd -S .\SQLEXPRESS -E -I -i database\002_add_email_and_auth_tokens.sql
sqlcmd -S .\SQLEXPRESS -E -I -i database\003_seed_team_users.sql
sqlcmd -S .\SQLEXPRESS -E -I -i database\004_reset_attempts_and_email_index.sql
```

Tham số `-I` bật `QUOTED_IDENTIFIER`, bắt buộc cho index chống trùng email. Script `003` chỉ thêm tài khoản của nhóm.

Hoặc mở từng script bằng SQL Server Management Studio (SSMS) và nhấn **Execute**. Các script đều idempotent nên có thể chạy lại an toàn.

## Bảng

- `Users`: tài khoản (`Username`, `Email`, `PasswordHash`, `CreatedAt`). Hỗ trợ đăng nhập bằng `Username` hoặc `Email`.
- `PasswordResetTokens`: mã xác minh quên mật khẩu (lưu dạng hash `CodeHash`, hết hạn sau 15 phút UTC, chỉ dùng 1 lần, bị hủy sau 5 lần nhập sai).
- `UserRememberTokens`: token duy trì đăng nhập cho tính năng **Remember me** (lưu dạng SHA-256 `TokenHash`, hết hạn sau 30 ngày UTC, có thể thu hồi).
- `Games`: người chơi, độ khó, kết quả, thời gian và số phát bắn.
- `Shots`: actor, tọa độ, kết quả và thời điểm của từng phát bắn.

## An toàn dữ liệu

- Không lưu password hoặc mã xác minh dạng plain text (dùng PBKDF2-SHA256 / SHA-256).
- Dùng parameterized query cho mọi truy vấn SQL.
- Không commit connection string hoặc thông tin SMTP chứa mật khẩu.
- Thời gian lưu dạng UTC.
- Thay đổi schema phải tạo script/migration mới (`002_...`, `003_...`), không sửa lịch sử migration đã chạy.

## Cấu hình kết nối & SMTP tùy chọn

Connection string mẫu nằm ở `src/BattleShip.Infrastructure/appsettings.json`. Mỗi máy phát triển có thể tạo `src/BattleShip.Infrastructure/appsettings.Development.json` (đã được `.gitignore` loại khỏi Git) để ghi đè connection string hoặc bổ sung cấu hình SMTP gửi email mã xác minh:

```json
{
  "ConnectionStrings": {
    "BattleShip": "Server=.\\SQLEXPRESS;Database=BattleShipDb;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "EnableSsl": true,
    "Username": "your-email@gmail.com",
    "Password": "your-app-password",
    "From": "your-email@gmail.com"
  }
}
```

Nếu chưa cấu hình mục `Smtp`, tính năng **Forgot Password** vẫn tạo và lưu mã xác minh đã băm vào SQL Server, đồng thời hiển thị mã ngay trên giao diện ở chế độ local/demo để kiểm thử đầy đủ luồng đặt lại mật khẩu.
