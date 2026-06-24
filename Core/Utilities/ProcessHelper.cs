using System.Diagnostics;

namespace EchoCL.Core.Utilities;

/// <summary>
/// 进程执行结果
/// </summary>
public class ProcessResult
{
    /// <summary>
    /// 进程退出代码
    /// </summary>
    public int ExitCode { get; init; }

    /// <summary>
    /// 标准输出内容
    /// </summary>
    public string StandardOutput { get; init; } = string.Empty;

    /// <summary>
    /// 标准错误输出内容
    /// </summary>
    public string StandardError { get; init; } = string.Empty;

    /// <summary>
    /// 进程是否成功执行（退出代码为0）
    /// </summary>
    public bool Success => ExitCode == 0;

    /// <summary>
    /// 进程执行时长
    /// </summary>
    public TimeSpan Duration { get; init; }
}

/// <summary>
/// 进程工具类
/// 提供进程启动、管理和监控功能
/// </summary>
public static class ProcessHelper
{
    /// <summary>
    /// 启动进程
    /// </summary>
    /// <param name="filePath">可执行文件路径</param>
    /// <param name="arguments">命令行参数</param>
    /// <param name="workingDirectory">工作目录</param>
    /// <param name="createNoWindow">是否创建窗口，默认为true</param>
    /// <returns>启动的进程对象</returns>
    public static Process StartProcess(string filePath, string? arguments = null, string? workingDirectory = null, bool createNoWindow = true)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("可执行文件路径不能为空", nameof(filePath));
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = filePath,
            Arguments = arguments ?? string.Empty,
            UseShellExecute = false,
            CreateNoWindow = createNoWindow,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true
        };

        if (!string.IsNullOrEmpty(workingDirectory))
        {
            startInfo.WorkingDirectory = workingDirectory;
        }

        var process = new Process { StartInfo = startInfo };
        process.Start();

        return process;
    }

    /// <summary>
    /// 异步启动进程并等待执行完成
    /// </summary>
    /// <param name="filePath">可执行文件路径</param>
    /// <param name="arguments">命令行参数</param>
    /// <param name="workingDirectory">工作目录</param>
    /// <param name="timeoutMs">超时时间（毫秒），默认为-1（无限等待）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>进程执行结果</returns>
    public static async Task<ProcessResult> StartProcessAsync(
        string filePath,
        string? arguments = null,
        string? workingDirectory = null,
        int timeoutMs = -1,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("可执行文件路径不能为空", nameof(filePath));
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = filePath,
            Arguments = arguments ?? string.Empty,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true
        };

        if (!string.IsNullOrEmpty(workingDirectory))
        {
            startInfo.WorkingDirectory = workingDirectory;
        }

        using var process = new Process { StartInfo = startInfo };
        var stopwatch = Stopwatch.StartNew();

        process.Start();

        // 异步读取输出
        var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);

        // 等待进程退出
        if (timeoutMs > 0)
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(timeoutMs);

            try
            {
                await process.WaitForExitAsync(cts.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // 超时，终止进程
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch
                {
                    // 忽略终止进程时的异常
                }

                return new ProcessResult
                {
                    ExitCode = -1,
                    StandardOutput = await outputTask,
                    StandardError = "进程执行超时",
                    Duration = stopwatch.Elapsed
                };
            }
        }
        else
        {
            await process.WaitForExitAsync(cancellationToken);
        }

        stopwatch.Stop();

        var output = await outputTask;
        var error = await errorTask;

        return new ProcessResult
        {
            ExitCode = process.ExitCode,
            StandardOutput = output,
            StandardError = error,
            Duration = stopwatch.Elapsed
        };
    }

    /// <summary>
    /// 异步启动进程并实时输出
    /// </summary>
    /// <param name="filePath">可执行文件路径</param>
    /// <param name="arguments">命令行参数</param>
    /// <param name="outputCallback">标准输出回调</param>
    /// <param name="errorCallback">错误输出回调</param>
    /// <param name="workingDirectory">工作目录</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>进程执行结果</returns>
    public static async Task<ProcessResult> StartProcessWithOutputAsync(
        string filePath,
        string? arguments = null,
        Action<string>? outputCallback = null,
        Action<string>? errorCallback = null,
        string? workingDirectory = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("可执行文件路径不能为空", nameof(filePath));
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = filePath,
            Arguments = arguments ?? string.Empty,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true
        };

        if (!string.IsNullOrEmpty(workingDirectory))
        {
            startInfo.WorkingDirectory = workingDirectory;
        }

        using var process = new Process { StartInfo = startInfo };
        var stopwatch = Stopwatch.StartNew();
        var outputBuilder = new System.Text.StringBuilder();
        var errorBuilder = new System.Text.StringBuilder();

        process.OutputDataReceived += (sender, e) =>
        {
            if (e.Data != null)
            {
                outputBuilder.AppendLine(e.Data);
                outputCallback?.Invoke(e.Data);
            }
        };

        process.ErrorDataReceived += (sender, e) =>
        {
            if (e.Data != null)
            {
                errorBuilder.AppendLine(e.Data);
                errorCallback?.Invoke(e.Data);
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync(cancellationToken);
        stopwatch.Stop();

        return new ProcessResult
        {
            ExitCode = process.ExitCode,
            StandardOutput = outputBuilder.ToString(),
            StandardError = errorBuilder.ToString(),
            Duration = stopwatch.Elapsed
        };
    }

    /// <summary>
    /// 终止指定进程ID的进程
    /// </summary>
    /// <param name="processId">进程ID</param>
    /// <param name="entireProcessTree">是否终止整个进程树，默认为true</param>
    public static void KillProcess(int processId, bool entireProcessTree = true)
    {
        try
        {
            var process = Process.GetProcessById(processId);
            process.Kill(entireProcessTree);
        }
        catch (ArgumentException)
        {
            // 进程不存在，忽略
        }
        catch (InvalidOperationException)
        {
            // 进程已退出，忽略
        }
    }

    /// <summary>
    /// 终止指定名称的所有进程
    /// </summary>
    /// <param name="processName">进程名称（不含扩展名）</param>
    /// <param name="entireProcessTree">是否终止整个进程树，默认为true</param>
    /// <returns>终止的进程数量</returns>
    public static int KillProcessesByName(string processName, bool entireProcessTree = true)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            throw new ArgumentException("进程名称不能为空", nameof(processName));
        }

        var processes = Process.GetProcessesByName(processName);
        var count = 0;

        foreach (var process in processes)
        {
            try
            {
                process.Kill(entireProcessTree);
                count++;
            }
            catch
            {
                // 忽略终止进程时的异常
            }
            finally
            {
                process.Dispose();
            }
        }

        return count;
    }

    /// <summary>
    /// 检查指定名称的进程是否正在运行
    /// </summary>
    /// <param name="processName">进程名称（不含扩展名）</param>
    /// <returns>如果进程正在运行返回true，否则返回false</returns>
    public static bool IsProcessRunning(string processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            throw new ArgumentException("进程名称不能为空", nameof(processName));
        }

        var processes = Process.GetProcessesByName(processName);
        var isRunning = processes.Length > 0;

        foreach (var process in processes)
        {
            process.Dispose();
        }

        return isRunning;
    }

    /// <summary>
    /// 获取指定名称的所有进程
    /// </summary>
    /// <param name="processName">进程名称（不含扩展名）</param>
    /// <returns>进程数组</returns>
    public static Process[] GetProcessesByName(string processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            throw new ArgumentException("进程名称不能为空", nameof(processName));
        }

        return Process.GetProcessesByName(processName);
    }

    /// <summary>
    /// 获取指定进程ID的进程
    /// </summary>
    /// <param name="processId">进程ID</param>
    /// <returns>进程对象，如果不存在则返回null</returns>
    public static Process? GetProcessById(int processId)
    {
        try
        {
            return Process.GetProcessById(processId);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// 获取所有正在运行的进程
    /// </summary>
    /// <returns>所有进程数组</returns>
    public static Process[] GetAllProcesses()
    {
        return Process.GetProcesses();
    }

    /// <summary>
    /// 等待进程退出
    /// </summary>
    /// <param name="processId">进程ID</param>
    /// <param name="timeoutMs">超时时间（毫秒），默认为-1（无限等待）</param>
    /// <returns>如果进程退出返回true，超时返回false</returns>
    public static bool WaitForExit(int processId, int timeoutMs = -1)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.WaitForExit(timeoutMs);
        }
        catch (ArgumentException)
        {
            // 进程不存在，视为已退出
            return true;
        }
    }

    /// <summary>
    /// 异步等待进程退出
    /// </summary>
    /// <param name="processId">进程ID</param>
    /// <param name="cancellationToken">取消令牌</param>
    public static async Task WaitForExitAsync(int processId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (ArgumentException)
        {
            // 进程不存在，视为已退出
        }
    }

    /// <summary>
    /// 启动进程并以管理员权限运行
    /// </summary>
    /// <param name="filePath">可执行文件路径</param>
    /// <param name="arguments">命令行参数</param>
    /// <param name="workingDirectory">工作目录</param>
    /// <returns>启动的进程对象，如果用户取消UAC则返回null</returns>
    public static Process? StartProcessAsAdmin(string filePath, string? arguments = null, string? workingDirectory = null)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("可执行文件路径不能为空", nameof(filePath));
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = filePath,
            Arguments = arguments ?? string.Empty,
            UseShellExecute = true,
            Verb = "runas",
            CreateNoWindow = false
        };

        if (!string.IsNullOrEmpty(workingDirectory))
        {
            startInfo.WorkingDirectory = workingDirectory;
        }

        try
        {
            var process = Process.Start(startInfo);
            return process;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // 用户取消了UAC提示
            return null;
        }
    }

    /// <summary>
    /// 打开文件或URL（使用系统默认程序）
    /// </summary>
    /// <param name="path">文件路径或URL</param>
    public static void OpenWithDefaultProgram(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("路径不能为空", nameof(path));
        }

        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = true
        });
    }

    /// <summary>
    /// 在资源管理器中打开指定目录
    /// </summary>
    /// <param name="directoryPath">目录路径</param>
    public static void OpenInExplorer(string directoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            throw new ArgumentException("目录路径不能为空", nameof(directoryPath));
        }

        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = directoryPath,
            UseShellExecute = true
        });
    }

    /// <summary>
    /// 在资源管理器中选中指定文件
    /// </summary>
    /// <param name="filePath">文件路径</param>
    public static void SelectInExplorer(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("文件路径不能为空", nameof(filePath));
        }

        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"/select,\"{filePath}\"",
            UseShellExecute = true
        });
    }
}