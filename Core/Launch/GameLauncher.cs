using System.Diagnostics;
using System.IO;
using System.Text.Json;
using EchoCL.Core.Version;
using EchoCL.Core.Utilities;

namespace EchoCL.Core.Launch;

/// <summary>
/// 游戏启动器类
/// 提供游戏启动、进程管理和日志输出功能
/// </summary>
public class GameLauncher
{
    /// <summary>
    /// 当前运行的游戏进程
    /// 存储最近启动的游戏进程对象，用于后续管理和监控
    /// </summary>
    private Process? _currentProcess;

    /// <summary>
    /// 构造函数
    /// 初始化游戏启动器
    /// </summary>
    public GameLauncher()
    {
    }

    /// <summary>
    /// 异步启动游戏
    /// 根据配置生成启动参数并启动游戏进程
    /// </summary>
    /// <param name="config">启动配置对象</param>
    /// <returns>启动的游戏进程对象</returns>
    public async Task<Process> LaunchAsync(LaunchConfig config)
    {
        // 加载版本信息
        var versionInfo = await VersionManager.LoadVersionInfoAsync(config.GetVersionJsonPath())
            ?? throw new InvalidOperationException($"无法加载版本信息: {config.GetVersionJsonPath()}");

        // 验证启动条件
        var validationResult = LaunchArgumentBuilder.ValidateLaunch(versionInfo, config);
        if (!validationResult.IsValid)
        {
            throw new InvalidOperationException($"启动验证失败:\n{validationResult.GetErrorMessage()}");
        }

        // 解压Natives库
        LaunchArgumentBuilder.ExtractNatives(versionInfo, config);

        // 生成启动参数
        var arguments = LaunchArgumentBuilder.Build(versionInfo, config);

        // 创建进程启动信息
        var startInfo = new ProcessStartInfo
        {
            FileName = config.JavaPath,
            Arguments = string.Join(" ", arguments),
            UseShellExecute = false,
            CreateNoWindow = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = config.GamePath
        };

        // 启动进程
        _currentProcess = new Process { StartInfo = startInfo };
        _currentProcess.Start();

        return _currentProcess;
    }

    /// <summary>
    /// 异步启动游戏并实时输出日志
    /// 启动游戏进程并通过回调函数实时输出游戏日志
    /// </summary>
    /// <param name="config">启动配置对象</param>
    /// <param name="logCallback">日志回调函数，接收日志行内容</param>
    /// <returns>启动的游戏进程对象</returns>
    public async Task<Process> LaunchWithLogAsync(LaunchConfig config, Action<string> logCallback)
    {
        // 加载版本信息
        var versionInfo = await VersionManager.LoadVersionInfoAsync(config.GetVersionJsonPath())
            ?? throw new InvalidOperationException($"无法加载版本信息: {config.GetVersionJsonPath()}");

        // 验证启动条件
        var validationResult = LaunchArgumentBuilder.ValidateLaunch(versionInfo, config);
        if (!validationResult.IsValid)
        {
            throw new InvalidOperationException($"启动验证失败:\n{validationResult.GetErrorMessage()}");
        }

        // 解压Natives库
        LaunchArgumentBuilder.ExtractNatives(versionInfo, config);

        // 生成启动参数
        var arguments = LaunchArgumentBuilder.Build(versionInfo, config);

        // 创建进程启动信息
        var startInfo = new ProcessStartInfo
        {
            FileName = config.JavaPath,
            Arguments = string.Join(" ", arguments),
            UseShellExecute = false,
            CreateNoWindow = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = config.GamePath
        };

        // 启动进程
        _currentProcess = new Process { StartInfo = startInfo };

        // 设置输出回调
        _currentProcess.OutputDataReceived += (sender, e) =>
        {
            if (e.Data != null)
            {
                logCallback(e.Data);
            }
        };

        _currentProcess.ErrorDataReceived += (sender, e) =>
        {
            if (e.Data != null)
            {
                logCallback($"[ERROR] {e.Data}");
            }
        };

        _currentProcess.Start();
        _currentProcess.BeginOutputReadLine();
        _currentProcess.BeginErrorReadLine();

        return _currentProcess;
    }

    /// <summary>
    /// 获取游戏进程（不启动，仅准备）
    /// 创建并配置游戏进程对象，但不实际启动进程
    /// </summary>
    /// <param name="config">启动配置对象</param>
    /// <returns>配置好的游戏进程对象（未启动）</returns>
    public async Task<Process> GetGameProcess(LaunchConfig config)
    {
        // 加载版本信息
        var versionInfo = await VersionManager.LoadVersionInfoAsync(config.GetVersionJsonPath())
            ?? throw new InvalidOperationException($"无法加载版本信息: {config.GetVersionJsonPath()}");

        // 验证启动条件
        var validationResult = LaunchArgumentBuilder.ValidateLaunch(versionInfo, config);
        if (!validationResult.IsValid)
        {
            throw new InvalidOperationException($"启动验证失败:\n{validationResult.GetErrorMessage()}");
        }

        // 解压Natives库
        LaunchArgumentBuilder.ExtractNatives(versionInfo, config);

        // 生成启动参数
        var arguments = LaunchArgumentBuilder.Build(versionInfo, config);

        // 创建进程启动信息
        var startInfo = new ProcessStartInfo
        {
            FileName = config.JavaPath,
            Arguments = string.Join(" ", arguments),
            UseShellExecute = false,
            CreateNoWindow = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = config.GamePath
        };

        // 创建进程对象但不启动
        _currentProcess = new Process { StartInfo = startInfo };

        return _currentProcess;
    }

    /// <summary>
    /// 终止游戏进程
    /// 强制终止当前运行的游戏进程及其子进程
    /// </summary>
    public void KillGame()
    {
        if (_currentProcess != null && !_currentProcess.HasExited)
        {
            try
            {
                _currentProcess.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // 进程已经退出，忽略异常
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // 无法终止进程，忽略异常
            }
        }
    }

    /// <summary>
    /// 检查游戏是否运行
    /// 检查当前管理的游戏进程是否仍在运行
    /// </summary>
    /// <returns>如果游戏正在运行返回true，否则返回false</returns>
    public bool IsGameRunning()
    {
        if (_currentProcess == null)
        {
            return false;
        }

        try
        {
            return !_currentProcess.HasExited;
        }
        catch (InvalidOperationException)
        {
            // 进程对象已失效
            return false;
        }
    }

    /// <summary>
    /// 等待游戏进程退出
    /// 异步等待当前游戏进程退出
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步等待的任务</returns>
    public async Task WaitForExitAsync(CancellationToken cancellationToken = default)
    {
        if (_currentProcess != null && !_currentProcess.HasExited)
        {
            await _currentProcess.WaitForExitAsync(cancellationToken);
        }
    }

    /// <summary>
    /// 获取游戏进程退出代码
    /// 返回游戏进程的退出状态代码
    /// </summary>
    /// <returns>进程退出代码，如果进程未退出或不存在返回-1</returns>
    public int GetExitCode()
    {
        if (_currentProcess == null || !_currentProcess.HasExited)
        {
            return -1;
        }

        try
        {
            return _currentProcess.ExitCode;
        }
        catch (InvalidOperationException)
        {
            return -1;
        }
    }

    /// <summary>
    /// 获取当前游戏进程对象
    /// 返回当前管理的游戏进程对象引用
    /// </summary>
    /// <returns>当前游戏进程对象，如果不存在则返回null</returns>
    public Process? GetCurrentProcess()
    {
        return _currentProcess;
    }

    /// <summary>
    /// 获取游戏进程ID
    /// 返回当前游戏进程的系统进程ID
    /// </summary>
    /// <returns>进程ID，如果进程不存在则返回-1</returns>
    public int GetProcessId()
    {
        if (_currentProcess == null)
        {
            return -1;
        }

        try
        {
            return _currentProcess.Id;
        }
        catch (InvalidOperationException)
        {
            return -1;
        }
    }

    /// <summary>
    /// 获取游戏进程运行时长
    /// 计算游戏进程从启动到当前的运行时长
    /// </summary>
    /// <returns>运行时长，如果进程不存在返回 TimeSpan.Zero</returns>
    public TimeSpan GetRuntime()
    {
        if (_currentProcess == null)
        {
            return TimeSpan.Zero;
        }

        try
        {
            return DateTime.Now - _currentProcess.StartTime;
        }
        catch (InvalidOperationException)
        {
            return TimeSpan.Zero;
        }
    }

    /// <summary>
    /// 检查指定进程名称的游戏是否正在运行
    /// 在系统中查找指定名称的游戏进程
    /// </summary>
    /// <param name="processName">进程名称（不含扩展名），如 "javaw"</param>
    /// <returns>如果找到正在运行的进程返回true，否则返回false</returns>
    public static bool IsProcessRunningByName(string processName)
    {
        return ProcessHelper.IsProcessRunning(processName);
    }

    /// <summary>
    /// 终止指定名称的所有游戏进程
    /// 在系统中查找并终止所有指定名称的进程
    /// </summary>
    /// <param name="processName">进程名称（不含扩展名），如 "javaw"</param>
    /// <returns>终止的进程数量</returns>
    public static int KillProcessesByName(string processName)
    {
        return ProcessHelper.KillProcessesByName(processName);
    }
}