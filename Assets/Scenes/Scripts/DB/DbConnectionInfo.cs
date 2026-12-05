using System.IO;
using System.Text;

namespace Database
{
    /// <summary>
    /// Единое место чтения строки подключения к PostgreSQL.
    /// Остальные DbContext'ы используют этот класс, чтобы не дублировать логику.
    /// </summary>
    public static class DbConnectionInfo
    {
        public const string DefaultConnectStr = "Host=localhost;Port=5432;Database=Extrusion;Username=postgres;Password=123";
        public const string ConnectFile = "connectData.info";

        public static string GetConnectionString()
        {
            FileInfo fileInfo = new FileInfo(ConnectFile);
            if (!fileInfo.Exists)
            {
                File.WriteAllText(ConnectFile, DefaultConnectStr, Encoding.UTF8);
            }

            return File.ReadAllText(ConnectFile, Encoding.UTF8).Trim();
        }
    }
}
