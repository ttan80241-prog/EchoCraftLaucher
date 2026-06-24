using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using EchoCL.Core.Version;
using EchoCL.Core.Utilities;

namespace EchoCL.Core.Launch;

/// <summary>
/// 启动参数生成核心类
/// 提供启动参数的构建、验证和Natives库处理功能
/// </summary>
public static class LaunchArgumentBuilder
{
    /// <summary>
    /// 根据版本信息和配置生成完整启动参数
    /// 包含JVM参数、ClassPath和游戏参数
    /// </summary>
    /// <param name="versionInfo">版本信息对象</param>
    /// <param name="config">启动配置对象</param>
    /// <returns>完整的启动参数列表</returns>
    public static List<string> Build(VersionInfo versionInfo, LaunchConfig config)
    {
        var arguments = new List<string>();

        // 添加JVM参数
        arguments.AddRange(BuildJvmArguments(versionInfo, config));

        // 添加ClassPath
        arguments.AddRange(BuildClassPath(versionInfo, config));

        // 添加主类
        if (!string.IsNullOrEmpty(versionInfo.MainClass))
        {
            arguments.Add(versionInfo.MainClass);
        }

        // 添加游戏参数
        arguments.AddRange(BuildGameArguments(versionInfo, config));

        return arguments;
    }

    /// <summary>
    /// 生成JVM参数
    /// 包括内存设置、Natives路径、自定义参数等
    /// </summary>
    /// <param name="versionInfo">版本信息对象</param>
    /// <param name="config">启动配置对象</param>
    /// <returns>JVM参数列表</returns>
    public static List<string> BuildJvmArguments(VersionInfo versionInfo, LaunchConfig config)
    {
        var jvmArgs = new List<string>();

        // 内存参数
        jvmArgs.Add($"-Xms{config.MinMemory}M");
        jvmArgs.Add($"-Xmx{config.MaxMemory}M");

        // Natives路径
        var nativesPath = GetNativesPath(config);
        jvmArgs.Add($"-Djava.library.path={nativesPath}");

        // 日志配置（如果存在）
        if (versionInfo.Logging?.Client?.File != null)
        {
            var logConfigPath = Path.Combine(config.GamePath, "log4j2.xml");
            if (versionInfo.Logging.Client.Argument != null)
            {
                var logArg = ReplaceArgumentVariables(versionInfo.Logging.Client.Argument, config, versionInfo);
                jvmArgs.Add(logArg);
            }
        }

        // 处理版本JSON中的JVM参数（新版本格式）
        if (versionInfo.Arguments?.Jvm != null)
        {
            foreach (var jvmArg in versionInfo.Arguments.Jvm)
            {
                if (jvmArg is string argString)
                {
                    // 检查平台规则
                    if (ShouldApplyArgument(argString, versionInfo))
                    {
                        var replacedArg = ReplaceArgumentVariables(argString, config, versionInfo);
                        jvmArgs.Add(replacedArg);
                    }
                }
                else if (jvmArg is ArgumentRule argRule)
                {
                    // 处理带规则的参数
                    if (ShouldApplyRule(argRule.Rules))
                    {
                        if (argRule.Value is string value)
                        {
                            var replacedValue = ReplaceArgumentVariables(value, config, versionInfo);
                            jvmArgs.Add(replacedValue);
                        }
                        else if (argRule.Value is List<string> values)
                        {
                            foreach (var v in values)
                            {
                                var replacedValue = ReplaceArgumentVariables(v, config, versionInfo);
                                jvmArgs.Add(replacedValue);
                            }
                        }
                    }
                }
            }
        }

        // 添加自定义JVM参数
        if (config.JvmArguments != null && config.JvmArguments.Count > 0)
        {
            jvmArgs.AddRange(config.JvmArguments);
        }

        return jvmArgs;
    }

    /// <summary>
    /// 生成ClassPath
    /// 包含所有依赖库路径和客户端JAR文件路径
    /// </summary>
    /// <param name="versionInfo">版本信息对象</param>
    /// <param name="config">启动配置对象</param>
    /// <returns>ClassPath参数列表</returns>
    public static List<string> BuildClassPath(VersionInfo versionInfo, LaunchConfig config)
    {
        var classPathArgs = new List<string>();
        var classPathEntries = new List<string>();

        // 添加库文件路径
        var librariesPath = config.GetLibrariesPath();
        foreach (var library in versionInfo.Libraries)
        {
            // 检查库是否适用于当前平台
            if (!ShouldApplyLibrary(library))
            {
                continue;
            }

            // 获取库文件路径
            string? libPath = null;

            if (library.Downloads?.Artifact?.Path != null)
            {
                // 使用下载信息中的路径
                libPath = Path.Combine(librariesPath, library.Downloads.Artifact.Path);
            }
            else if (library.Path != null)
            {
                // 使用Maven坐标生成的路径
                libPath = Path.Combine(librariesPath, library.Path);
            }

            if (!string.IsNullOrEmpty(libPath) && File.Exists(libPath))
            {
                classPathEntries.Add(libPath);
            }
        }

        // 添加客户端JAR文件路径
        var clientJarPath = config.GetClientJarPath();
        if (File.Exists(clientJarPath))
        {
            classPathEntries.Add(clientJarPath);
        }

        // 构建ClassPath参数
        if (classPathEntries.Count > 0)
        {
            var classPath = string.Join(Path.PathSeparator, classPathEntries);
            classPathArgs.Add("-cp");
            classPathArgs.Add(classPath);
        }

        return classPathArgs;
    }

    /// <summary>
    /// 生成游戏参数
    /// 处理版本JSON中的game参数，替换变量，兼容新旧版本格式
    /// </summary>
    /// <param name="versionInfo">版本信息对象</param>
    /// <param name="config">启动配置对象</param>
    /// <returns>游戏参数列表</returns>
    public static List<string> BuildGameArguments(VersionInfo versionInfo, LaunchConfig config)
    {
        var gameArgs = new List<string>();

        // 处理新版本格式（arguments.game数组）
        if (versionInfo.Arguments?.Game != null)
        {
            foreach (var gameArg in versionInfo.Arguments.Game)
            {
                if (gameArg is string argString)
                {
                    var replacedArg = ReplaceArgumentVariables(argString, config, versionInfo);
                    gameArgs.Add(replacedArg);
                }
                else if (gameArg is ArgumentRule argRule)
                {
                    // 处理带规则的参数
                    if (ShouldApplyRule(argRule.Rules))
                    {
                        if (argRule.Value is string value)
                        {
                            var replacedValue = ReplaceArgumentVariables(value, config, versionInfo);
                            gameArgs.Add(replacedValue);
                        }
                        else if (argRule.Value is List<string> values)
                        {
                            foreach (var v in values)
                            {
                                var replacedValue = ReplaceArgumentVariables(v, config, versionInfo);
                                gameArgs.Add(replacedValue);
                            }
                        }
                    }
                }
            }
        }
        // 处理旧版本格式（minecraftArguments字符串）
        else if (!string.IsNullOrEmpty(versionInfo.MinecraftArguments))
        {
            var args = versionInfo.MinecraftArguments.Split(' ');
            foreach (var arg in args)
            {
                var replacedArg = ReplaceArgumentVariables(arg, config, versionInfo);
                gameArgs.Add(replacedArg);
            }
        }

        // 添加窗口大小参数
        if (config.Width > 0 && config.Height > 0)
        {
            gameArgs.Add("--width");
            gameArgs.Add(config.Width.ToString());
            gameArgs.Add("--height");
            gameArgs.Add(config.Height.ToString());
        }

        // 添加全屏参数
        if (config.IsFullscreen)
        {
            gameArgs.Add("--fullscreen");
        }

        // 添加演示模式参数
        if (config.EnableDemo)
        {
            gameArgs.Add("--demo");
        }

        // 添加自动连接服务器参数
        if (!string.IsNullOrEmpty(config.ServerAddress))
        {
            gameArgs.Add("--server");
            gameArgs.Add(config.ServerAddress);
            gameArgs.Add("--port");
            // 解析端口，默认为25565
            var parts = config.ServerAddress.Split(':');
            if (parts.Length > 1 && int.TryParse(parts[1], out var port))
            {
                gameArgs.Add(port.ToString());
            }
            else
            {
                gameArgs.Add("25565");
            }
        }

        return gameArgs;
    }

    /// <summary>
    /// 替换参数中的变量
    /// 将Minecraft启动参数中的占位符替换为实际值
    /// </summary>
    /// <param name="arg">包含变量的参数字符串</param>
    /// <param name="config">启动配置对象</param>
    /// <param name="versionInfo">版本信息对象</param>
    /// <returns>替换变量后的参数字符串</returns>
    public static string ReplaceArgumentVariables(string arg, LaunchConfig config, VersionInfo versionInfo)
    {
        // 获取资源索引名称
        var assetsIndexName = versionInfo.AssetIndex?.Id ?? versionInfo.Assets ?? "legacy";

        // 定义变量映射
        var replacements = new Dictionary<string, string>
        {
            // 玩家信息
            ["${auth_player_name}"] = config.Account.Name,
            ["${auth_uuid}"] = config.Account.Uuid,
            ["${auth_access_token}"] = config.Account.AccessToken,
            ["${user_type}"] = config.Account.Type == Auth.AccountType.Microsoft ? "msa" : "mojang",

            // 版本信息
            ["${version_name}"] = versionInfo.Id ?? config.VersionId,
            ["${version_type}"] = versionInfo.Type ?? "release",

            // 路径信息
            ["${game_directory}"] = config.GamePath,
            ["${assets_root}"] = config.GetAssetsPath(),
            ["${assets_index_name}"] = assetsIndexName,
            ["${natives_directory}"] = GetNativesPath(config),

            // 客户端路径
            ["${clientjar}"] = config.GetClientJarPath(),
            ["${classpath_separator}"] = Path.PathSeparator.ToString(),

            // 日志路径
            ["${path}"] = versionInfo.Logging?.Client?.File != null
                ? Path.Combine(config.GamePath, "log4j2.xml")
                : string.Empty
        };

        // 执行替换
        var result = arg;
        foreach (var replacement in replacements)
        {
            result = result.Replace(replacement.Key, replacement.Value);
        }

        return result;
    }

    /// <summary>
    /// 获取Natives目录路径
    /// 如果配置中指定了路径则使用指定路径，否则使用版本目录下的natives子目录
    /// </summary>
    /// <param name="config">启动配置对象</param>
    /// <returns>Natives目录路径</returns>
    public static string GetNativesPath(LaunchConfig config)
    {
        if (!string.IsNullOrEmpty(config.NativesPath))
        {
            return config.NativesPath;
        }

        return Path.Combine(config.GetVersionPath(), "natives");
    }

    /// <summary>
    /// 解压Natives库到目标目录
    /// 从库文件中提取平台相关的本地库文件
    /// </summary>
    /// <param name="versionInfo">版本信息对象</param>
    /// <param name="config">启动配置对象</param>
    /// <param name="overwrite">是否覆盖已存在的文件，默认为true</param>
    public static void ExtractNatives(VersionInfo versionInfo, LaunchConfig config, bool overwrite = true)
    {
        var nativesPath = GetNativesPath(config);
        FileHelper.EnsureDirectoryExists(nativesPath);

        var librariesPath = config.GetLibrariesPath();
        var platform = GetCurrentPlatform();

        foreach (var library in versionInfo.Natives)
        {
            if (!ShouldApplyLibrary(library))
            {
                continue;
            }

            // 获取Native库的分类器名称
            if (library.Natives == null || !library.Natives.TryGetValue(platform, out var classifier))
            {
                continue;
            }

            // 获取Native库的下载信息
            DownloadInfo? nativeDownload = null;
            if (library.Downloads?.Classifiers != null)
            {
                nativeDownload = library.Downloads.Classifiers.GetValueOrDefault(classifier);
            }

            // 计算Native库文件路径
            string? nativePath = null;
            if (nativeDownload?.Path != null)
            {
                nativePath = Path.Combine(librariesPath, nativeDownload.Path);
            }
            else if (library.Name != null)
            {
                // 从Maven坐标构建路径
                var parts = library.Name.Split(':');
                if (parts.Length >= 3)
                {
                    var group = parts[0].Replace('.', '/');
                    var artifact = parts[1];
                    var version = parts[2];
                    nativePath = Path.Combine(librariesPath, group, artifact, version, $"{artifact}-{version}-{classifier}.jar");
                }
            }

            if (string.IsNullOrEmpty(nativePath) || !File.Exists(nativePath))
            {
                continue;
            }

            // 解压Native库
            ExtractNativeJar(nativePath, nativesPath, library.Extract, overwrite);
        }
    }

    /// <summary>
    /// 解压单个Native库JAR文件
    /// </summary>
    /// <param name="jarPath">JAR文件路径</param>
    /// <param name="destPath">目标目录路径</param>
    /// <param name="extractInfo">提取信息（排除规则）</param>
    /// <param name="overwrite">是否覆盖已存在的文件</param>
    private static void ExtractNativeJar(string jarPath, string destPath, ExtractInfo? extractInfo, bool overwrite)
    {
        using var archive = ZipFile.OpenRead(jarPath);

        foreach (var entry in archive.Entries)
        {
            // 跳过目录条目
            if (string.IsNullOrEmpty(entry.Name) && entry.FullName.EndsWith('/'))
            {
                continue;
            }

            // 检查排除规则
            if (extractInfo?.Exclude != null)
            {
                var shouldExclude = false;
                foreach (var excludePattern in extractInfo.Exclude)
                {
                    if (entry.FullName.StartsWith(excludePattern))
                    {
                        shouldExclude = true;
                        break;
                    }
                }

                if (shouldExclude)
                {
                    continue;
                }
            }

            // 解压文件
            var filePath = Path.Combine(destPath, entry.FullName);
            var directory = Path.GetDirectoryName(filePath);

            if (!string.IsNullOrEmpty(directory))
            {
                FileHelper.EnsureDirectoryExists(directory);
            }

            // 检查是否覆盖
            if (!overwrite && File.Exists(filePath))
            {
                continue;
            }

            entry.ExtractToFile(filePath, overwrite);
        }
    }

    /// <summary>
    /// 验证启动条件
    /// 检查Java、游戏文件等是否存在且符合要求
    /// </summary>
    /// <param name="versionInfo">版本信息对象</param>
    /// <param name="config">启动配置对象</param>
    /// <returns>验证结果，包含是否成功和错误信息</returns>
    public static LaunchValidationResult ValidateLaunch(VersionInfo versionInfo, LaunchConfig config)
    {
        var errors = new List<string>();

        // 检查Java路径
        if (string.IsNullOrEmpty(config.JavaPath))
        {
            errors.Add("Java路径未设置");
        }
        else if (!File.Exists(config.JavaPath))
        {
            errors.Add($"Java可执行文件不存在: {config.JavaPath}");
        }

        // 检查游戏根目录
        if (string.IsNullOrEmpty(config.GamePath))
        {
            errors.Add("游戏根路径未设置");
        }
        else if (!Directory.Exists(config.GamePath))
        {
            errors.Add($"游戏根目录不存在: {config.GamePath}");
        }

        // 检查版本JSON文件
        var versionJsonPath = config.GetVersionJsonPath();
        if (!File.Exists(versionJsonPath))
        {
            errors.Add($"版本JSON文件不存在: {versionJsonPath}");
        }

        // 检查客户端JAR文件
        var clientJarPath = config.GetClientJarPath();
        if (!File.Exists(clientJarPath))
        {
            errors.Add($"客户端JAR文件不存在: {clientJarPath}");
        }

        // 检查主类
        if (string.IsNullOrEmpty(versionInfo.MainClass))
        {
            errors.Add("版本JSON中未指定主类");
        }

        // 检查账号信息
        if (config.Account == null)
        {
            errors.Add("账号信息未设置");
        }
        else
        {
            if (string.IsNullOrEmpty(config.Account.Name))
            {
                errors.Add("账号用户名未设置");
            }

            if (string.IsNullOrEmpty(config.Account.Uuid))
            {
                errors.Add("账号UUID未设置");
            }
        }

        // 检查内存设置
        if (config.MinMemory <= 0)
        {
            errors.Add("最小内存设置无效");
        }

        if (config.MaxMemory <= 0)
        {
            errors.Add("最大内存设置无效");
        }

        if (config.MinMemory > config.MaxMemory)
        {
            errors.Add("最小内存不能大于最大内存");
        }

        // 检查必要的库文件
        var missingLibraries = new List<string>();
        var librariesPath = config.GetLibrariesPath();

        foreach (var library in versionInfo.Libraries)
        {
            if (!ShouldApplyLibrary(library))
            {
                continue;
            }

            string? libPath = null;
            if (library.Downloads?.Artifact?.Path != null)
            {
                libPath = Path.Combine(librariesPath, library.Downloads.Artifact.Path);
            }
            else if (library.Path != null)
            {
                libPath = Path.Combine(librariesPath, library.Path);
            }

            if (!string.IsNullOrEmpty(libPath) && !File.Exists(libPath))
            {
                missingLibraries.Add(library.Name ?? libPath);
            }
        }

        if (missingLibraries.Count > 0)
        {
            errors.Add($"缺少库文件: {string.Join(", ", missingLibraries.Take(5))}");
            if (missingLibraries.Count > 5)
            {
                errors.Add($"... 以及其他 {missingLibraries.Count - 5} 个库文件");
            }
        }

        return new LaunchValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors
        };
    }

    /// <summary>
    /// 获取当前操作系统平台标识
    /// </summary>
    /// <returns>平台标识字符串（windows, linux, osx）</returns>
    private static string GetCurrentPlatform()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return "windows";
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return "linux";
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            return "osx";
        }

        return "windows"; // 默认返回Windows
    }

    /// <summary>
    /// 判断库是否适用于当前平台
    /// </summary>
    /// <param name="library">库条目对象</param>
    /// <returns>如果库适用于当前平台返回true，否则返回false</returns>
    private static bool ShouldApplyLibrary(LibraryEntry library)
    {
        if (library.Rules == null || library.Rules.Count == 0)
        {
            return true;
        }

        return ShouldApplyRule(library.Rules);
    }

    /// <summary>
    /// 判断参数是否适用于当前平台
    /// </summary>
    /// <param name="arg">参数字符串</param>
    /// <param name="versionInfo">版本信息对象</param>
    /// <returns>如果参数适用于当前平台返回true，否则返回false</returns>
    private static bool ShouldApplyArgument(string arg, VersionInfo versionInfo)
    {
        // 简单参数默认适用
        return true;
    }

    /// <summary>
    /// 判断规则是否适用于当前平台
    /// </summary>
    /// <param name="rules">规则列表</param>
    /// <returns>如果规则适用于当前平台返回true，否则返回false</returns>
    private static bool ShouldApplyRule(List<RuleEntry>? rules)
    {
        if (rules == null || rules.Count == 0)
        {
            return true;
        }

        var currentPlatform = GetCurrentPlatform();
        var currentArch = RuntimeInformation.ProcessArchitecture == Architecture.X64 ? "x64" : "x86";

        var allowed = false;

        foreach (var rule in rules)
        {
            var matchesOs = rule.Os == null ||
                (rule.Os.Name == currentPlatform &&
                 (string.IsNullOrEmpty(rule.Os.Arch) || rule.Os.Arch == currentArch));

            if (rule.Action == "allow")
            {
                if (matchesOs)
                {
                    allowed = true;
                }
            }
            else if (rule.Action == "disallow")
            {
                if (matchesOs)
                {
                    allowed = false;
                }
            }
        }

        // 如果没有明确的allow规则，默认允许
        if (!rules.Any(r => r.Action == "allow"))
        {
            allowed = true;
        }

        return allowed;
    }
}

/// <summary>
/// 启动验证结果
/// 包含验证是否成功和错误信息列表
/// </summary>
public class LaunchValidationResult
{
    /// <summary>
    /// 验证是否成功
    /// 如果所有检查都通过则为true，否则为false
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// 错误信息列表
    /// 包含所有验证失败的错误描述
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// 获取错误信息汇总字符串
    /// </summary>
    /// <returns>所有错误信息的汇总字符串</returns>
    public string GetErrorMessage()
    {
        return string.Join("\n", Errors);
    }
}