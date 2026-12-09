USE BattleShipDb;
GO

-- Index có điều kiện (filtered index) cần các tuỳ chọn này; sqlcmd mặc định tắt QUOTED_IDENTIFIER.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Tạo lại index chống trùng email cho máy đã chạy 002 mà thiếu tuỳ chọn trên
IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = 'UX_Users_Email'
      AND object_id = OBJECT_ID('dbo.Users')
)
BEGIN
    CREATE UNIQUE INDEX UX_Users_Email
        ON dbo.Users (Email)
        WHERE Email IS NOT NULL;
END
GO

-- 2. Đếm số lần nhập sai mã đặt lại mật khẩu
IF COL_LENGTH('dbo.PasswordResetTokens', 'FailedAttempts') IS NULL
BEGIN
    ALTER TABLE dbo.PasswordResetTokens
    ADD FailedAttempts INT NOT NULL
        CONSTRAINT DF_PasswordResetTokens_FailedAttempts DEFAULT 0;
END
GO
