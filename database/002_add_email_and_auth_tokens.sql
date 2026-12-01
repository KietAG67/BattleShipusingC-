USE BattleShipDb;
GO

-- 1. Thêm cột Email vào bảng Users (tương thích dữ liệu cũ: cho phép NULL nhưng không trùng khi có giá trị)
IF COL_LENGTH('dbo.Users', 'Email') IS NULL
BEGIN
    ALTER TABLE dbo.Users
    ADD Email NVARCHAR(255) NULL;
END
GO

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

-- 2. Bảng lưu mã xác minh quên mật khẩu (lưu dạng hash + thời hạn UTC, dùng một lần)
IF OBJECT_ID('dbo.PasswordResetTokens') IS NULL
BEGIN
    CREATE TABLE dbo.PasswordResetTokens (
        Id BIGINT IDENTITY PRIMARY KEY,
        UserId INT NOT NULL,
        CodeHash NVARCHAR(255) NOT NULL,
        ExpiresAt DATETIME2 NOT NULL,
        UsedAt DATETIME2 NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_PasswordResetTokens_Users
            FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
    );
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_PasswordResetTokens_UserId_ExpiresAt'
      AND object_id = OBJECT_ID('dbo.PasswordResetTokens')
)
BEGIN
    CREATE INDEX IX_PasswordResetTokens_UserId_ExpiresAt
        ON dbo.PasswordResetTokens (UserId, ExpiresAt);
END
GO

-- 3. Bảng lưu token "Remember me" (chỉ lưu SHA-256 hash của token, không bao giờ lưu mật khẩu)
IF OBJECT_ID('dbo.UserRememberTokens') IS NULL
BEGIN
    CREATE TABLE dbo.UserRememberTokens (
        Id BIGINT IDENTITY PRIMARY KEY,
        UserId INT NOT NULL,
        TokenHash NVARCHAR(128) NOT NULL,
        ExpiresAt DATETIME2 NOT NULL,
        RevokedAt DATETIME2 NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_UserRememberTokens_Users
            FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
    );
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = 'UX_UserRememberTokens_TokenHash'
      AND object_id = OBJECT_ID('dbo.UserRememberTokens')
)
BEGIN
    CREATE UNIQUE INDEX UX_UserRememberTokens_TokenHash
        ON dbo.UserRememberTokens (TokenHash);
END
GO
