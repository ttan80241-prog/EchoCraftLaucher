using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace EchoCL.UI.Themes
{
    /// <summary>
    /// 主题颜色配置类
    /// 包含主题所需的所有颜色定义
    /// </summary>
    public class ThemeColors
    {
        /// <summary>
        /// 背景色 - 主要背景颜色
        /// </summary>
        public Color Background { get; set; }

        /// <summary>
        /// 前景色 - 主要文字颜色
        /// </summary>
        public Color Foreground { get; set; }

        /// <summary>
        /// 强调色 - 主要强调颜色（用于按钮、链接等）
        /// </summary>
        public Color Accent { get; set; }

        /// <summary>
        /// 浅强调色 - 强调色的浅色版本（用于悬停状态）
        /// </summary>
        public Color AccentLight { get; set; }

        /// <summary>
        /// 深强调色 - 强调色的深色版本（用于按下状态）
        /// </summary>
        public Color AccentDark { get; set; }

        /// <summary>
        /// 边框色 - 边框和分隔线颜色
        /// </summary>
        public Color Border { get; set; }

        /// <summary>
        /// 卡片背景色 - 卡片容器背景颜色
        /// </summary>
        public Color CardBackground { get; set; }

        /// <summary>
        /// 侧边栏背景色 - 侧边栏背景颜色
        /// </summary>
        public Color SidebarBackground { get; set; }

        /// <summary>
        /// 获取背景色画笔
        /// </summary>
        public SolidColorBrush BackgroundBrush => new SolidColorBrush(Background);

        /// <summary>
        /// 获取前景色画笔
        /// </summary>
        public SolidColorBrush ForegroundBrush => new SolidColorBrush(Foreground);

        /// <summary>
        /// 获取强调色画笔
        /// </summary>
        public SolidColorBrush AccentBrush => new SolidColorBrush(Accent);

        /// <summary>
        /// 获取浅强调色画笔
        /// </summary>
        public SolidColorBrush AccentLightBrush => new SolidColorBrush(AccentLight);

        /// <summary>
        /// 获取深强调色画笔
        /// </summary>
        public SolidColorBrush AccentDarkBrush => new SolidColorBrush(AccentDark);

        /// <summary>
        /// 获取边框色画笔
        /// </summary>
        public SolidColorBrush BorderBrush => new SolidColorBrush(Border);

        /// <summary>
        /// 获取卡片背景色画笔
        /// </summary>
        public SolidColorBrush CardBackgroundBrush => new SolidColorBrush(CardBackground);

        /// <summary>
        /// 获取侧边栏背景色画笔
        /// </summary>
        public SolidColorBrush SidebarBackgroundBrush => new SolidColorBrush(SidebarBackground);
    }

    /// <summary>
    /// 主题管理类
    /// 负责管理和切换应用程序主题
    /// </summary>
    public class ThemeManager
    {
        /// <summary>
        /// 单例实例
        /// </summary>
        private static ThemeManager? _instance;

        /// <summary>
        /// 获取主题管理器单例实例
        /// </summary>
        public static ThemeManager Instance => _instance ??= new ThemeManager();

        /// <summary>
        /// 当前主题名称
        /// </summary>
        private string _currentTheme = "Light";

        /// <summary>
        /// 获取或设置当前主题名称
        /// </summary>
        public string CurrentTheme
        {
            get => _currentTheme;
            set
            {
                if (_currentTheme != value && AvailableThemes.Contains(value))
                {
                    _currentTheme = value;
                    ApplyTheme(value);
                    OnThemeChanged?.Invoke(value);
                }
            }
        }

        /// <summary>
        /// 可用主题列表
        /// 包含：Light（浅色）、Dark（深色）、Blue（蓝色）、Purple（紫色）
        /// </summary>
        public IReadOnlyList<string> AvailableThemes { get; } = new List<string>
        {
            "Light",
            "Dark",
            "Blue",
            "Purple",
            "Green",
            "Red",
            "Orange",
            "Pink",
            "Teal"
        };

        /// <summary>
        /// 主题变更事件
        /// 当主题切换时触发
        /// </summary>
        public event Action<string>? OnThemeChanged;

        /// <summary>
        /// 私有构造函数，防止外部实例化
        /// </summary>
        private ThemeManager() { }

        /// <summary>
        /// 应用主题到整个应用程序
        /// </summary>
        /// <param name="themeName">主题名称（Light/Dark/Blue/Purple）</param>
        public void ApplyTheme(string themeName)
        {
            // 获取当前应用程序
            var app = Application.Current;
            if (app == null) return;

            // 获取主题颜色配置
            var colors = GetThemeColors(themeName);

            // 更新应用程序资源
            UpdateApplicationResources(app, colors, themeName);

            _currentTheme = themeName;
        }

        /// <summary>
        /// 更新应用程序资源字典
        /// </summary>
        /// <param name="app">应用程序实例</param>
        /// <param name="colors">主题颜色配置</param>
        /// <param name="themeName">主题名称</param>
        private void UpdateApplicationResources(Application app, ThemeColors colors, string themeName)
        {
            // 更新颜色资源 - 直接替换已有资源的值
            app.Resources["ThemeBackground"] = new SolidColorBrush(colors.Background);
            app.Resources["ThemeForeground"] = new SolidColorBrush(colors.Foreground);
            app.Resources["ThemeAccent"] = new SolidColorBrush(colors.Accent);
            app.Resources["ThemeAccentLight"] = new SolidColorBrush(colors.AccentLight);
            app.Resources["ThemeAccentDark"] = new SolidColorBrush(colors.AccentDark);
            app.Resources["ThemeBorder"] = new SolidColorBrush(colors.Border);
            app.Resources["ThemeCardBackground"] = new SolidColorBrush(colors.CardBackground);
            app.Resources["ThemeSidebarBackground"] = new SolidColorBrush(colors.SidebarBackground);
            app.Resources["CurrentThemeName"] = themeName;

            // 计算语义化颜色
            var isDark = themeName != "Light";
            var textPrimary = isDark ? Color.FromRgb(0xFF, 0xFF, 0xFF) : Color.FromRgb(0x1A, 0x1A, 0x1A);
            var textSecondary = isDark ? Color.FromRgb(0xAA, 0xAA, 0xAA) : Color.FromRgb(0x55, 0x55, 0x55);
            var textTertiary = isDark ? Color.FromRgb(0x77, 0x77, 0x77) : Color.FromRgb(0x99, 0x99, 0x99);
            var bgCardAlt = isDark ? Color.FromRgb(0x35, 0x35, 0x35) : Color.FromRgb(0xF8, 0xF8, 0xF8);
            var bgHover = LightenColor(colors.Accent, 0.85);
            var bgPressed = LightenColor(colors.Accent, 0.7);
            var bgDisabled = isDark ? Color.FromRgb(0x38, 0x38, 0x38) : Color.FromRgb(0xF5, 0xF5, 0xF5);
            var borderDefault = isDark ? Color.FromRgb(0x55, 0x55, 0x55) : Color.FromRgb(0xD1, 0xD1, 0xD1);

            app.Resources["TextPrimaryBrush"] = new SolidColorBrush(textPrimary);
            app.Resources["TextSecondaryBrush"] = new SolidColorBrush(textSecondary);
            app.Resources["TextTertiaryBrush"] = new SolidColorBrush(textTertiary);
            app.Resources["TextAccentBrush"] = new SolidColorBrush(colors.Accent);
            app.Resources["TextOnAccentBrush"] = new SolidColorBrush(Colors.White);

            app.Resources["BgCardBrush"] = new SolidColorBrush(colors.CardBackground);
            app.Resources["BgCardAltBrush"] = new SolidColorBrush(bgCardAlt);
            app.Resources["BgHoverBrush"] = new SolidColorBrush(bgHover);
            app.Resources["BgPressedBrush"] = new SolidColorBrush(bgPressed);
            app.Resources["BgDisabledBrush"] = new SolidColorBrush(bgDisabled);

            app.Resources["BorderDefaultBrush"] = new SolidColorBrush(borderDefault);
            app.Resources["BorderLightBrush"] = new SolidColorBrush(colors.Border);
            app.Resources["BorderAccentBrush"] = new SolidColorBrush(colors.Accent);
        }

        private static Color LightenColor(Color color, double amount)
        {
            var r = (byte)(color.R + (255 - color.R) * (1 - amount));
            var g = (byte)(color.G + (255 - color.G) * (1 - amount));
            var b = (byte)(color.B + (255 - color.B) * (1 - amount));
            return Color.FromRgb(r, g, b);
        }

        /// <summary>
        /// 获取主题颜色配置
        /// </summary>
        /// <param name="themeName">主题名称</param>
        /// <returns>主题颜色配置对象</returns>
        public ThemeColors GetThemeColors(string themeName)
        {
            return themeName switch
            {
                // 浅色主题 - Windows 11 Fluent 风格
                "Light" => new ThemeColors
                {
                    Background = (Color)ColorConverter.ConvertFromString("#F3F3F3"),
                    Foreground = (Color)ColorConverter.ConvertFromString("#1A1A1A"),
                    Accent = (Color)ColorConverter.ConvertFromString("#0078D4"),
                    AccentLight = (Color)ColorConverter.ConvertFromString("#E5F3FF"),
                    AccentDark = (Color)ColorConverter.ConvertFromString("#005A9E"),
                    Border = (Color)ColorConverter.ConvertFromString("#E5E5E5"),
                    CardBackground = (Color)ColorConverter.ConvertFromString("#FFFFFF"),
                    SidebarBackground = (Color)ColorConverter.ConvertFromString("#FFFFFF")
                },

                // 深色主题 - Windows 11 Fluent 风格
                "Dark" => new ThemeColors
                {
                    Background = (Color)ColorConverter.ConvertFromString("#202020"),
                    Foreground = (Color)ColorConverter.ConvertFromString("#FFFFFF"),
                    Accent = (Color)ColorConverter.ConvertFromString("#60CDFF"),
                    AccentLight = (Color)ColorConverter.ConvertFromString("#1A3A4A"),
                    AccentDark = (Color)ColorConverter.ConvertFromString("#3AA8E0"),
                    Border = (Color)ColorConverter.ConvertFromString("#3D3D3D"),
                    CardBackground = (Color)ColorConverter.ConvertFromString("#2D2D2D"),
                    SidebarBackground = (Color)ColorConverter.ConvertFromString("#2D2D2D")
                },

                // 蓝色主题 - 强调蓝色调
                "Blue" => new ThemeColors
                {
                    Background = (Color)ColorConverter.ConvertFromString("#0A1E2E"),
                    Foreground = (Color)ColorConverter.ConvertFromString("#FFFFFF"),
                    Accent = (Color)ColorConverter.ConvertFromString("#00B4D8"),
                    AccentLight = (Color)ColorConverter.ConvertFromString("#1A3A5A"),
                    AccentDark = (Color)ColorConverter.ConvertFromString("#0077B6"),
                    Border = (Color)ColorConverter.ConvertFromString("#1E3A5A"),
                    CardBackground = (Color)ColorConverter.ConvertFromString("#0D2136"),
                    SidebarBackground = (Color)ColorConverter.ConvertFromString("#0D2136")
                },

                // 紫色主题 - 强调紫色调
                "Purple" => new ThemeColors
                {
                    Background = (Color)ColorConverter.ConvertFromString("#1A1625"),
                    Foreground = (Color)ColorConverter.ConvertFromString("#FFFFFF"),
                    Accent = (Color)ColorConverter.ConvertFromString("#B185DB"),
                    AccentLight = (Color)ColorConverter.ConvertFromString("#2D2440"),
                    AccentDark = (Color)ColorConverter.ConvertFromString("#8B5CB8"),
                    Border = (Color)ColorConverter.ConvertFromString("#3D3055"),
                    CardBackground = (Color)ColorConverter.ConvertFromString("#241E32"),
                    SidebarBackground = (Color)ColorConverter.ConvertFromString("#241E32")
                },

                // 绿色主题 - 自然清新
                "Green" => new ThemeColors
                {
                    Background = (Color)ColorConverter.ConvertFromString("#0D1F12"),
                    Foreground = (Color)ColorConverter.ConvertFromString("#FFFFFF"),
                    Accent = (Color)ColorConverter.ConvertFromString("#6BCB77"),
                    AccentLight = (Color)ColorConverter.ConvertFromString("#1A3D22"),
                    AccentDark = (Color)ColorConverter.ConvertFromString("#4CAF50"),
                    Border = (Color)ColorConverter.ConvertFromString("#2D5A38"),
                    CardBackground = (Color)ColorConverter.ConvertFromString("#152B1A"),
                    SidebarBackground = (Color)ColorConverter.ConvertFromString("#152B1A")
                },

                // 红色主题 - 热情活力
                "Red" => new ThemeColors
                {
                    Background = (Color)ColorConverter.ConvertFromString("#1F0D0D"),
                    Foreground = (Color)ColorConverter.ConvertFromString("#FFFFFF"),
                    Accent = (Color)ColorConverter.ConvertFromString("#FF6B6B"),
                    AccentLight = (Color)ColorConverter.ConvertFromString("#3D1A1A"),
                    AccentDark = (Color)ColorConverter.ConvertFromString("#E63946"),
                    Border = (Color)ColorConverter.ConvertFromString("#5A2D2D"),
                    CardBackground = (Color)ColorConverter.ConvertFromString("#2B1515"),
                    SidebarBackground = (Color)ColorConverter.ConvertFromString("#2B1515")
                },

                // 橙色主题 - 温暖活力
                "Orange" => new ThemeColors
                {
                    Background = (Color)ColorConverter.ConvertFromString("#1F1508"),
                    Foreground = (Color)ColorConverter.ConvertFromString("#FFFFFF"),
                    Accent = (Color)ColorConverter.ConvertFromString("#FFA500"),
                    AccentLight = (Color)ColorConverter.ConvertFromString("#3D2A10"),
                    AccentDark = (Color)ColorConverter.ConvertFromString("#FF8C00"),
                    Border = (Color)ColorConverter.ConvertFromString("#5A4218"),
                    CardBackground = (Color)ColorConverter.ConvertFromString("#2B1E0A"),
                    SidebarBackground = (Color)ColorConverter.ConvertFromString("#2B1E0A")
                },

                // 粉色主题 - 浪漫甜美
                "Pink" => new ThemeColors
                {
                    Background = (Color)ColorConverter.ConvertFromString("#1F0D18"),
                    Foreground = (Color)ColorConverter.ConvertFromString("#FFFFFF"),
                    Accent = (Color)ColorConverter.ConvertFromString("#FF69B4"),
                    AccentLight = (Color)ColorConverter.ConvertFromString("#3D1A2D"),
                    AccentDark = (Color)ColorConverter.ConvertFromString("#FF1493"),
                    Border = (Color)ColorConverter.ConvertFromString("#5A2D45"),
                    CardBackground = (Color)ColorConverter.ConvertFromString("#2B1520"),
                    SidebarBackground = (Color)ColorConverter.ConvertFromString("#2B1520")
                },

                // 青色主题 - 清新科技
                "Teal" => new ThemeColors
                {
                    Background = (Color)ColorConverter.ConvertFromString("#0D1A1F"),
                    Foreground = (Color)ColorConverter.ConvertFromString("#FFFFFF"),
                    Accent = (Color)ColorConverter.ConvertFromString("#00CED1"),
                    AccentLight = (Color)ColorConverter.ConvertFromString("#1A2D32"),
                    AccentDark = (Color)ColorConverter.ConvertFromString("#008B8B"),
                    Border = (Color)ColorConverter.ConvertFromString("#1A3D40"),
                    CardBackground = (Color)ColorConverter.ConvertFromString("#152328"),
                    SidebarBackground = (Color)ColorConverter.ConvertFromString("#152328")
                },

                // 默认返回浅色主题
                _ => new ThemeColors
                {
                    Background = (Color)ColorConverter.ConvertFromString("#F3F3F3"),
                    Foreground = (Color)ColorConverter.ConvertFromString("#1A1A1A"),
                    Accent = (Color)ColorConverter.ConvertFromString("#0078D4"),
                    AccentLight = (Color)ColorConverter.ConvertFromString("#E5F3FF"),
                    AccentDark = (Color)ColorConverter.ConvertFromString("#005A9E"),
                    Border = (Color)ColorConverter.ConvertFromString("#E5E5E5"),
                    CardBackground = (Color)ColorConverter.ConvertFromString("#FFFFFF"),
                    SidebarBackground = (Color)ColorConverter.ConvertFromString("#FFFFFF")
                }
            };
        }

        /// <summary>
        /// 初始化主题管理器
        /// 在应用程序启动时调用
        /// </summary>
        /// <param name="defaultTheme">默认主题名称，默认为 Light</param>
        public void Initialize(string defaultTheme = "Light")
        {
            ApplyTheme(defaultTheme);
        }
    }
}