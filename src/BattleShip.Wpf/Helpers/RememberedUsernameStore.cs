using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace BattleShip.Wpf.Helpers
{
    /// <summary>
    /// Ghi nhớ phiên đăng nhập trên máy người chơi (file JSON trong AppData\Local).
    /// Chỉ lưu tên đăng nhập và token phiên ngẫu nhiên (hash nằm trên SQL Server), KHÔNG bao giờ lưu mật khẩu.
    /// </summary>
    public static class RememberedUsernameStore
    {
        private const string FolderName = "BattleShip";
        private const string FileName = "remembered-user.json";

        private static string FilePath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            FolderName,
            FileName);

        /// <summary>Tên đã ghi nhớ; null nếu chưa có hoặc file không đọc được.</summary>
        public static string? Load() => LoadSession()?.Username;

        /// <summary>Tải thông tin phiên đã ghi nhớ (tên đăng nhập + token).</summary>
        public static RememberedUser? LoadSession()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    return null;
                }

                var json = File.ReadAllText(FilePath);
                return JsonSerializer.Deserialize<RememberedUser>(json);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                Trace.TraceWarning(ex.ToString());
                return null;
            }
        }

        public static void Save(string username) => SaveSession(username, rememberToken: null);

        public static void SaveSession(string username, string? rememberToken)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.WriteAllText(FilePath, JsonSerializer.Serialize(new RememberedUser(username, rememberToken)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Trace.TraceWarning(ex.ToString());
            }
        }

        public static void Clear()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    File.Delete(FilePath);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Trace.TraceWarning(ex.ToString());
            }
        }

        public sealed record RememberedUser(string? Username, string? RememberToken = null);
    }
}
