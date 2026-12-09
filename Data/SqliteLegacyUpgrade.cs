using Microsoft.Data.Sqlite;

namespace MultiMediaRoomReservationSystem.Data;

// SQLite development databases are created with EnsureCreated(), which cannot add new
// tables/columns to an existing file. If an old database from before accounts existed is
// found, keep it as a backup and let the app create a fresh one.
public static class SqliteLegacyUpgrade
{
    public static void BackUpOldDatabaseIfNeeded(string path, ILogger logger)
    {
        if (!File.Exists(path))
            return;

        bool hasReservations, hasUsers;
        using (var connection = new SqliteConnection($"Data Source={path}"))
        {
            connection.Open();
            hasReservations = TableExists(connection, "Reservations");
            hasUsers = TableExists(connection, "Users");
        }

        if (!hasReservations || hasUsers)
            return;

        SqliteConnection.ClearAllPools();
        var backup = $"{path}.old-{DateTime.Now:yyyyMMddHHmmss}";
        File.Move(path, backup);
        logger.LogWarning("Old database layout found. It was kept as {Backup} and a new database will be created.", backup);
    }

    private static bool TableExists(SqliteConnection connection, string table)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=$name";
        command.Parameters.AddWithValue("$name", table);
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }
}
