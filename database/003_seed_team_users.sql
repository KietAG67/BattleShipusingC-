USE BattleShipDb;
GO

-- Seed 4 tài khoản thành viên nhóm (mật khẩu đã được băm bằng PBKDF2-SHA256 100.000 vòng + salt ngẫu nhiên,
-- tương thích trực tiếp với BattleShip.Infrastructure.PasswordHasher).
-- Script có thể chạy lặp lại nhiều lần an toàn (idempotent).

DECLARE @SeedUsers TABLE (
    Username NVARCHAR(50) NOT NULL,
    Email NVARCHAR(255) NOT NULL,
    PasswordHash NVARCHAR(255) NOT NULL
);

INSERT INTO @SeedUsers (Username, Email, PasswordHash)
VALUES
    (N'kiet',  N'kiet@battleship.local',  N'v1$100000$TFc95X0xk8JF4WnMeI0USA==$u4cv089uyycRKpkC7WaJfb9bANnbSRRcX23vj1qk5gM='),
    (N'sydev', N'sydev@battleship.local', N'v1$100000$yv5rmfDEWGU4gOXVVIzrCw==$bc5p3clH8M8lLwWZnIBUvHbOiX8TgxkhcxD7UC9ybkY='),
    (N'nam',   N'nam@battleship.local',   N'v1$100000$ZGDxX/9H0Qj44cyPiOtd4g==$VXNPrLBy/Ob1BYE6J7+e8aIjpvbBgdLdOL//2XBa9OE='),
    (N'phat',  N'phat@battleship.local',  N'v1$100000$Nwg27UuK2nPZKsIyznJD1A==$t8m2O49IehB1/itnzj27M9xKpypRwfY+cZFYL8Bw1OI=');

-- Thêm mới nếu Username chưa tồn tại
INSERT INTO dbo.Users (Username, Email, PasswordHash, CreatedAt)
SELECT s.Username, s.Email, s.PasswordHash, SYSUTCDATETIME()
FROM @SeedUsers s
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.Users u WHERE u.Username = s.Username
);

-- Nếu tài khoản đã tồn tại từ trước nhưng chưa có Email thì bổ sung Email
UPDATE u
SET u.Email = s.Email
FROM dbo.Users u
INNER JOIN @SeedUsers s ON u.Username = s.Username
WHERE u.Email IS NULL
  AND NOT EXISTS (
      SELECT 1 FROM dbo.Users otherUser WHERE otherUser.Email = s.Email
  );
GO
