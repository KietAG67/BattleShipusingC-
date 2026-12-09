using Microsoft.Data.SqlClient;

namespace BattleShip.Wpf.Services
{
    /// <summary>Đổi lỗi SQL Server thành thông báo cho người chơi.</summary>
    public static class DatabaseErrors
    {
        public const string UnavailableMessage = "Cannot connect to the database. Check that SQL Server is running.";
        public const string OutdatedMessage = "The database is out of date. Run all scripts in the database folder.";

        private const int InvalidColumnNumber = 207;
        private const int InvalidObjectNumber = 208;

        public static string Describe(SqlException exception) => Describe(exception.Number);

        public static string Describe(int errorNumber) =>
            errorNumber is InvalidColumnNumber or InvalidObjectNumber ? OutdatedMessage : UnavailableMessage;
    }
}
