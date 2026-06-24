using Microsoft.Data.Sqlite;
using System.IO;
using EchoCL.Configs;
using EchoCL.Helpers;
using EchoCL.Models.Account;
using EchoCL.Models.Instance;

namespace EchoCL.Services;

public interface IDatabaseService
{
    Task InitializeAsync();
    Task SaveAccountAsync(AccountProfile account);
    Task<AccountProfile?> GetAccountAsync(string id);
    Task<List<AccountProfile>> GetAllAccountsAsync();
    Task DeleteAccountAsync(string id);
    Task UpdateAccountTokenAsync(string id, string accessToken, DateTime expiresAt);
    Task SaveInstanceAsync(GameInstance instance);
    Task<GameInstance?> GetInstanceAsync(string id);
    Task<List<GameInstance>> GetAllInstancesAsync();
    Task DeleteInstanceAsync(string id);
    Task SaveDownloadCacheAsync(DownloadCache cache);
    Task<DownloadCache?> GetDownloadCacheAsync(string url);
    Task CleanDownloadCacheAsync(DateTime olderThan);
}

public class DatabaseService : IDatabaseService
{
    private readonly string _dbPath;

    public DatabaseService(ConfigManager configManager)
    {
        FileHelper.EnsureDirectoryExists(configManager.Current.LauncherDataPath);
        _dbPath = Path.Combine(configManager.Current.LauncherDataPath, "launcher.db");
    }

    public async Task InitializeAsync()
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        await CreateAccountsTable(connection);
        await CreateInstancesTable(connection);
        await CreateDownloadCacheTable(connection);
    }

    private async Task CreateAccountsTable(SqliteConnection connection)
    {
        var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS accounts (
                id TEXT PRIMARY KEY,
                name TEXT NOT NULL,
                type TEXT NOT NULL,
                uuid TEXT,
                access_token TEXT,
                refresh_token TEXT,
                expires_at TEXT,
                skin_url TEXT,
                cape_url TEXT,
                created_at TEXT NOT NULL,
                last_used_at TEXT
            )";
        await command.ExecuteNonQueryAsync();
    }

    private async Task CreateInstancesTable(SqliteConnection connection)
    {
        var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS instances (
                id TEXT PRIMARY KEY,
                name TEXT NOT NULL,
                version_id TEXT NOT NULL,
                game_dir TEXT NOT NULL,
                java_path TEXT,
                min_heap_size INTEGER DEFAULT 2048,
                max_heap_size INTEGER DEFAULT 4096,
                vm_args TEXT,
                game_args TEXT,
                window_width INTEGER DEFAULT 854,
                window_height INTEGER DEFAULT 480,
                created_at TEXT NOT NULL,
                last_played_at TEXT
            )";
        await command.ExecuteNonQueryAsync();
    }

    private async Task CreateDownloadCacheTable(SqliteConnection connection)
    {
        var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS download_cache (
                url TEXT PRIMARY KEY,
                path TEXT NOT NULL,
                hash TEXT,
                size INTEGER,
                downloaded_at TEXT NOT NULL
            )";
        await command.ExecuteNonQueryAsync();
    }

    public async Task SaveAccountAsync(AccountProfile account)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT OR REPLACE INTO accounts (
                id, name, type, uuid, access_token, refresh_token, 
                expires_at, skin_url, cape_url, created_at, last_used_at
            ) VALUES (
                @id, @name, @type, @uuid, @access_token, @refresh_token,
                @expires_at, @skin_url, @cape_url, @created_at, @last_used_at
            )";

        command.Parameters.AddWithValue("@id", account.Id);
        command.Parameters.AddWithValue("@name", account.Name);
        command.Parameters.AddWithValue("@type", account.AccountType);
        command.Parameters.AddWithValue("@uuid", account.Uuid ?? string.Empty);
        command.Parameters.AddWithValue("@access_token", account.AccessToken ?? string.Empty);
        command.Parameters.AddWithValue("@refresh_token", account.RefreshToken ?? string.Empty);
        command.Parameters.AddWithValue("@expires_at", account.ExpiresAt?.ToString("o") ?? string.Empty);
        command.Parameters.AddWithValue("@skin_url", account.SkinUrl ?? string.Empty);
        command.Parameters.AddWithValue("@cape_url", account.CapeUrl ?? string.Empty);
        command.Parameters.AddWithValue("@created_at", account.CreatedAt.ToString("o"));
        command.Parameters.AddWithValue("@last_used_at", account.LastUsedAt?.ToString("o") ?? string.Empty);

        await command.ExecuteNonQueryAsync();
    }

    public async Task<AccountProfile?> GetAccountAsync(string id)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM accounts WHERE id = @id";
        command.Parameters.AddWithValue("@id", id);

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new AccountProfile
            {
                Id = reader.GetString(0),
                Name = reader.GetString(1),
                AccountType = reader.GetString(2),
                Uuid = reader.IsDBNull(3) ? null : reader.GetString(3),
                AccessToken = reader.IsDBNull(4) ? null : reader.GetString(4),
                RefreshToken = reader.IsDBNull(5) ? null : reader.GetString(5),
                ExpiresAt = reader.IsDBNull(6) ? null : DateTime.Parse(reader.GetString(6)),
                SkinUrl = reader.IsDBNull(7) ? null : reader.GetString(7),
                CapeUrl = reader.IsDBNull(8) ? null : reader.GetString(8),
                CreatedAt = DateTime.Parse(reader.GetString(9)),
                LastUsedAt = reader.IsDBNull(10) ? null : DateTime.Parse(reader.GetString(10))
            };
        }

        return null;
    }

    public async Task<List<AccountProfile>> GetAllAccountsAsync()
    {
        var accounts = new List<AccountProfile>();

        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM accounts ORDER BY last_used_at DESC";

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            accounts.Add(new AccountProfile
            {
                Id = reader.GetString(0),
                Name = reader.GetString(1),
                AccountType = reader.GetString(2),
                Uuid = reader.IsDBNull(3) ? null : reader.GetString(3),
                AccessToken = reader.IsDBNull(4) ? null : reader.GetString(4),
                RefreshToken = reader.IsDBNull(5) ? null : reader.GetString(5),
                ExpiresAt = reader.IsDBNull(6) ? null : DateTime.Parse(reader.GetString(6)),
                SkinUrl = reader.IsDBNull(7) ? null : reader.GetString(7),
                CapeUrl = reader.IsDBNull(8) ? null : reader.GetString(8),
                CreatedAt = DateTime.Parse(reader.GetString(9)),
                LastUsedAt = reader.IsDBNull(10) ? null : DateTime.Parse(reader.GetString(10))
            });
        }

        return accounts;
    }

    public async Task DeleteAccountAsync(string id)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM accounts WHERE id = @id";
        command.Parameters.AddWithValue("@id", id);

        await command.ExecuteNonQueryAsync();
    }

    public async Task UpdateAccountTokenAsync(string id, string accessToken, DateTime expiresAt)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            UPDATE accounts 
            SET access_token = @access_token, expires_at = @expires_at, last_used_at = @last_used_at
            WHERE id = @id";

        command.Parameters.AddWithValue("@id", id);
        command.Parameters.AddWithValue("@access_token", accessToken);
        command.Parameters.AddWithValue("@expires_at", expiresAt.ToString("o"));
        command.Parameters.AddWithValue("@last_used_at", DateTime.Now.ToString("o"));

        await command.ExecuteNonQueryAsync();
    }

    public async Task SaveInstanceAsync(GameInstance instance)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT OR REPLACE INTO instances (
                id, name, version_id, game_dir, java_path, min_heap_size, max_heap_size,
                vm_args, game_args, window_width, window_height, created_at, last_played_at
            ) VALUES (
                @id, @name, @version_id, @game_dir, @java_path, @min_heap_size, @max_heap_size,
                @vm_args, @game_args, @window_width, @window_height, @created_at, @last_played_at
            )";

        command.Parameters.AddWithValue("@id", instance.Id);
        command.Parameters.AddWithValue("@name", instance.Name);
        command.Parameters.AddWithValue("@version_id", instance.VersionId);
        command.Parameters.AddWithValue("@game_dir", instance.GameDir ?? string.Empty);
        command.Parameters.AddWithValue("@java_path", instance.JavaPath ?? string.Empty);
        command.Parameters.AddWithValue("@min_heap_size", instance.Config?.MinMemory ?? 512);
        command.Parameters.AddWithValue("@max_heap_size", instance.Config?.MaxMemory ?? 4096);
        command.Parameters.AddWithValue("@vm_args", instance.Config?.CustomJvmArgs ?? string.Empty);
        command.Parameters.AddWithValue("@game_args", instance.Config?.CustomGameArgs ?? string.Empty);
        command.Parameters.AddWithValue("@window_width", instance.Config?.WindowWidth ?? 854);
        command.Parameters.AddWithValue("@window_height", instance.Config?.WindowHeight ?? 480);
        command.Parameters.AddWithValue("@created_at", instance.CreatedAt.ToString("o"));
        command.Parameters.AddWithValue("@last_played_at", instance.LastPlayedAt == default ? string.Empty : instance.LastPlayedAt.ToString("o"));

        await command.ExecuteNonQueryAsync();
    }

    public async Task<GameInstance?> GetInstanceAsync(string id)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM instances WHERE id = @id";
        command.Parameters.AddWithValue("@id", id);

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new GameInstance
            {
                Id = reader.GetString(0),
                Name = reader.GetString(1),
                VersionId = reader.GetString(2),
                GameDir = reader.IsDBNull(3) ? null : reader.GetString(3) ?? string.Empty,
                JavaPath = reader.IsDBNull(4) ? null : reader.GetString(4),
                Config = new InstanceConfig
                {
                    MinMemory = reader.GetInt32(5),
                    MaxMemory = reader.GetInt32(6),
                    CustomJvmArgs = reader.IsDBNull(7) ? null : reader.GetString(7),
                    CustomGameArgs = reader.IsDBNull(8) ? null : reader.GetString(8),
                    WindowWidth = reader.GetInt32(9),
                    WindowHeight = reader.GetInt32(10)
                },
                CreatedAt = DateTime.Parse(reader.GetString(11)),
                LastPlayedAt = reader.IsDBNull(12) ? default : DateTime.Parse(reader.GetString(12))
            };
        }

        return null;
    }

    public async Task<List<GameInstance>> GetAllInstancesAsync()
    {
        var instances = new List<GameInstance>();

        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM instances ORDER BY last_played_at DESC";

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            instances.Add(new GameInstance
            {
                Id = reader.GetString(0),
                Name = reader.GetString(1),
                VersionId = reader.GetString(2),
                GameDir = reader.IsDBNull(3) ? null : reader.GetString(3) ?? string.Empty,
                JavaPath = reader.IsDBNull(4) ? null : reader.GetString(4),
                Config = new InstanceConfig
                {
                    MinMemory = reader.GetInt32(5),
                    MaxMemory = reader.GetInt32(6),
                    CustomJvmArgs = reader.IsDBNull(7) ? null : reader.GetString(7),
                    CustomGameArgs = reader.IsDBNull(8) ? null : reader.GetString(8),
                    WindowWidth = reader.GetInt32(9),
                    WindowHeight = reader.GetInt32(10)
                },
                CreatedAt = DateTime.Parse(reader.GetString(11)),
                LastPlayedAt = reader.IsDBNull(12) ? default : DateTime.Parse(reader.GetString(12))
            });
        }

        return instances;
    }

    public async Task DeleteInstanceAsync(string id)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM instances WHERE id = @id";
        command.Parameters.AddWithValue("@id", id);

        await command.ExecuteNonQueryAsync();
    }

    public async Task SaveDownloadCacheAsync(DownloadCache cache)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT OR REPLACE INTO download_cache (url, path, hash, size, downloaded_at)
            VALUES (@url, @path, @hash, @size, @downloaded_at)";

        command.Parameters.AddWithValue("@url", cache.Url);
        command.Parameters.AddWithValue("@path", cache.Path);
        command.Parameters.AddWithValue("@hash", cache.Hash ?? string.Empty);
        command.Parameters.AddWithValue("@size", cache.Size);
        command.Parameters.AddWithValue("@downloaded_at", cache.DownloadedAt.ToString("o"));

        await command.ExecuteNonQueryAsync();
    }

    public async Task<DownloadCache?> GetDownloadCacheAsync(string url)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM download_cache WHERE url = @url";
        command.Parameters.AddWithValue("@url", url);

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new DownloadCache
            {
                Url = reader.GetString(0),
                Path = reader.GetString(1),
                Hash = reader.IsDBNull(2) ? null : reader.GetString(2),
                Size = reader.GetInt64(3),
                DownloadedAt = DateTime.Parse(reader.GetString(4))
            };
        }

        return null;
    }

    public async Task CleanDownloadCacheAsync(DateTime olderThan)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM download_cache WHERE downloaded_at < @older_than";
        command.Parameters.AddWithValue("@older_than", olderThan.ToString("o"));

        await command.ExecuteNonQueryAsync();
    }
}

public class DownloadCache
{
    public string Url { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string? Hash { get; set; }
    public long Size { get; set; }
    public DateTime DownloadedAt { get; set; }
}
