using System.IO;
using System.Text.Json;

namespace EchoCL.Configs;

public class ConfigManager
{
    private readonly string _configPath;
    private AppConfig _currentConfig = new();

    public AppConfig Current => _currentConfig;

    public event Action<AppConfig>? ConfigChanged;

    public ConfigManager(string configPath)
    {
        _configPath = configPath;
    }

    public void Load()
    {
        try
        {
            if (File.Exists(_configPath))
            {
                var json = File.ReadAllText(_configPath);
                var config = JsonSerializer.Deserialize<AppConfig>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    WriteIndented = true
                });

                if (config != null)
                {
                    _currentConfig = config;
                    EnsurePaths();
                    return;
                }
            }
        }
        catch
        {
            // 配置加载失败时使用默认值
        }

        _currentConfig = new AppConfig();
        EnsurePaths();
        Save();
    }

    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(_configPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var json = JsonSerializer.Serialize(_currentConfig, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            File.WriteAllText(_configPath, json);
            ConfigChanged?.Invoke(_currentConfig);
        }
        catch
        {
            // 保存失败时静默处理
        }
    }

    public void Update(Action<AppConfig> updateAction)
    {
        updateAction(_currentConfig);
        Save();
    }

    public void Reset()
    {
        _currentConfig = new AppConfig();
        EnsurePaths();
        Save();
    }

    private void EnsurePaths()
    {
        try
        {
            if (!string.IsNullOrEmpty(_currentConfig.LauncherDataPath))
                Directory.CreateDirectory(_currentConfig.LauncherDataPath);

            if (!string.IsNullOrEmpty(_currentConfig.JreStoragePath))
                Directory.CreateDirectory(_currentConfig.JreStoragePath);

            if (!string.IsNullOrEmpty(_currentConfig.BackupPath))
                Directory.CreateDirectory(_currentConfig.BackupPath);
        }
        catch
        {
            // 忽略路径创建失败
        }
    }
}
