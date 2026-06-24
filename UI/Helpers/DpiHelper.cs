using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace EchoCL.UI.Helpers
{
    /// <summary>
    /// 高DPI适配帮助类
    /// 提供DPI相关的检测和缩放功能
    /// </summary>
    public static class DpiHelper
    {
        #region Windows API 声明

        /// <summary>
        /// 获取窗口DPI
        /// </summary>
        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hwnd);

        /// <summary>
        /// 释放设备上下文
        /// </summary>
        [DllImport("gdi32.dll")]
        private static extern int GetDeviceCaps(IntPtr hdc, int nIndex);

        /// <summary>
        /// 释放DC
        /// </summary>
        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

        /// <summary>
        /// 设备能力：每逻辑英寸的水平像素数
        /// </summary>
        private const int LOGPIXELSX = 88;

        /// <summary>
        /// 设备能力：每逻辑英寸的垂直像素数
        /// </summary>
        private const int LOGPIXELSY = 90;

        #endregion

        #region DPI感知级别

        /// <summary>
        /// DPI感知级别枚举
        /// </summary>
        public enum DpiAwarenessLevel
        {
            /// <summary>
            /// 无DPI感知
            /// </summary>
            Unaware = 0,

            /// <summary>
            /// 系统级DPI感知
            /// </summary>
            SystemAware = 1,

            /// <summary>
            /// 每显示器DPI感知
            /// </summary>
            PerMonitorAware = 2
        }

        #endregion

        #region 私有字段

        /// <summary>
        /// 缓存的DPI缩放比例
        /// </summary>
        private static double _cachedDpiScaleX = 1.0;

        /// <summary>
        /// 缓存的DPI缩放比例Y
        /// </summary>
        private static double _cachedDpiScaleY = 1.0;

        /// <summary>
        /// 是否已初始化
        /// </summary>
        private static bool _initialized = false;

        /// <summary>
        /// 标准DPI值（96 DPI）
        /// </summary>
        private const double StandardDpi = 96.0;

        #endregion

        #region 公共属性

        /// <summary>
        /// 获取当前DPI缩放比例（X轴）
        /// </summary>
        public static double DpiScaleX
        {
            get
            {
                EnsureInitialized();
                return _cachedDpiScaleX;
            }
        }

        /// <summary>
        /// 获取当前DPI缩放比例（Y轴）
        /// </summary>
        public static double DpiScaleY
        {
            get
            {
                EnsureInitialized();
                return _cachedDpiScaleY;
            }
        }

        /// <summary>
        /// 获取当前DPI缩放比例（取X和Y的平均值）
        /// </summary>
        public static double DpiScale
        {
            get
            {
                EnsureInitialized();
                return (_cachedDpiScaleX + _cachedDpiScaleY) / 2.0;
            }
        }

        /// <summary>
        /// 获取当前水平DPI值
        /// </summary>
        public static double CurrentDpiX => StandardDpi * DpiScaleX;

        /// <summary>
        /// 获取当前垂直DPI值
        /// </summary>
        public static double CurrentDpiY => StandardDpi * DpiScaleY;

        /// <summary>
        /// 检查是否为高DPI环境
        /// 高DPI定义为缩放比例大于1.25（即125%缩放）
        /// </summary>
        public static bool IsHighDpi => DpiScale > 1.25;

        /// <summary>
        /// 检查是否为标准DPI（96 DPI，100%缩放）
        /// </summary>
        public static bool IsStandardDpi => Math.Abs(DpiScale - 1.0) < 0.01;

        #endregion

        #region 公共方法

        /// <summary>
        /// 获取当前DPI缩放比例
        /// </summary>
        /// <returns>DPI缩放比例（1.0 = 100%）</returns>
        public static double GetDpiScale()
        {
            return DpiScale;
        }

        /// <summary>
        /// 根据DPI缩放值（双精度浮点数）
        /// </summary>
        /// <param name="value">原始值</param>
        /// <returns>缩放后的值</returns>
        public static double ScaleValue(double value)
        {
            return value * DpiScale;
        }

        /// <summary>
        /// 根据DPI缩放值（单精度浮点数）
        /// </summary>
        /// <param name="value">原始值</param>
        /// <returns>缩放后的值</returns>
        public static float ScaleValue(float value)
        {
            return (float)(value * DpiScale);
        }

        /// <summary <summary>
        /// 根据DPI缩放值（整数）
        /// </summary>
        /// <param name="value">原始值</param>
        /// <returns>缩放后的值（四舍五入）</returns>
        public static int ScaleValue(int value)
        {
            return (int)Math.Round(value * DpiScale);
        }

        /// <summary>
        /// 根据DPI缩放尺寸
        /// </summary>
        /// <param name="size">原始尺寸</param>
        /// <returns>缩放后的尺寸</returns>
        public static Size ScaleSize(Size size)
        {
            return new Size(
                size.Width * DpiScaleX,
                size.Height * DpiScaleY
            );
        }

        /// <summary>
        /// 根据DPI缩放点坐标
        /// </summary>
        /// <param name="point">原始点坐标</param>
        /// <returns>缩放后的点坐标</returns>
        public static Point ScalePoint(Point point)
        {
            return new Point(
                point.X * DpiScaleX,
                point.Y * DpiScaleY
            );
        }

        /// <summary>
        /// 根据DPI缩放矩形
        /// </summary>
        /// <param name="rect">原始矩形</param>
        /// <returns>缩放后的矩形</returns>
        public static Rect ScaleRect(Rect rect)
        {
            return new Rect(
                rect.X * DpiScaleX,
                rect.Y * DpiScaleY,
                rect.Width * DpiScaleX,
                rect.Height * DpiScaleY
            );
        }

        /// <summary>
        /// 根据DPI反向缩放值（从缩放值还原到原始值）
        /// </summary>
        /// <param name="value">缩放后的值</param>
        /// <returns>原始值</returns>
        public static double UnscaleValue(double value)
        {
            return value / DpiScale;
        }

        /// <summary>
        /// 根据DPI反向缩放值（整数）
        /// </summary>
        /// <param name="value">缩放后的值</param>
        /// <returns>原始值（四舍五入）</returns>
        public static int UnscaleValue(int value)
        {
            return (int)Math.Round(value / DpiScale);
        }

        /// <summary>
        /// 检查是否为高DPI环境
        /// </summary>
        /// <returns>如果是高DPI返回true，否则返回false</returns>
        public static bool CheckIsHighDpi()
        {
            return IsHighDpi;
        }

        /// <summary>
        /// 配置DPI感知模式
        /// 应在应用程序启动时调用
        /// </summary>
        /// <param name="level">DPI感知级别</param>
        public static void ConfigureDpiAwareness(DpiAwarenessLevel level = DpiAwarenessLevel.PerMonitorAware)
        {
            try
            {
                // 在.NET 4.6及以上版本，可以通过app.config配置DPI感知
                // 这里我们尝试使用Windows API进行配置

                // 对于WPF应用程序，默认已经是Per-Monitor DPI Aware
                // 只需要确保正确处理DPI变化事件

                // 初始化DPI值
                InitializeDpiValues();
            }
            catch (Exception ex)
            {
                // 记录错误但不抛出异常
                System.Diagnostics.Debug.WriteLine($"配置DPI感知失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取窗口的DPI缩放比例
        /// </summary>
        /// <param name="window">窗口对象</param>
        /// <returns>DPI缩放比例</returns>
        public static double GetWindowDpiScale(Window window)
        {
            if (window == null)
                return DpiScale;

            try
            {
                // 获取窗口句柄
                var hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero)
                    return DpiScale;

                // 获取窗口DPI
                var hdc = GetDC(hwnd);
                if (hdc == IntPtr.Zero)
                    return DpiScale;

                try
                {
                    int dpiX = GetDeviceCaps(hdc, LOGPIXELSX);
                    return dpiX / StandardDpi;
                }
                finally
                {
                    ReleaseDC(hwnd, hdc);
                }
            }
            catch
            {
                return DpiScale;
            }
        }

        /// <summary>
        /// 刷新DPI值
        /// 当DPI设置发生变化时调用
        /// </summary>
        public static void RefreshDpiValues()
        {
            _initialized = false;
            InitializeDpiValues();
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 确保已初始化
        /// </summary>
        private static void EnsureInitialized()
        {
            if (!_initialized)
            {
                InitializeDpiValues();
            }
        }

        /// <summary>
        /// 初始化DPI值
        /// </summary>
        private static void InitializeDpiValues()
        {
            try
            {
                // 获取屏幕DC
                IntPtr hdc = GetDC(IntPtr.Zero);
                if (hdc != IntPtr.Zero)
                {
                    try
                    {
                        // 获取DPI值
                        int dpiX = GetDeviceCaps(hdc, LOGPIXELSX);
                        int dpiY = GetDeviceCaps(hdc, LOGPIXELSY);

                        // 计算缩放比例
                        _cachedDpiScaleX = dpiX / StandardDpi;
                        _cachedDpiScaleY = dpiY / StandardDpi;
                    }
                    finally
                    {
                        ReleaseDC(IntPtr.Zero, hdc);
                    }
                }
                else
                {
                    // 如果无法获取DPI，使用默认值
                    _cachedDpiScaleX = 1.0;
                    _cachedDpiScaleY = 1.0;
                }

                _initialized = true;
            }
            catch (Exception ex)
            {
                // 记录错误
                System.Diagnostics.Debug.WriteLine($"初始化DPI值失败: {ex.Message}");

                // 使用默认值
                _cachedDpiScaleX = 1.0;
                _cachedDpiScaleY = 1.0;
                _initialized = true;
            }
        }

        #endregion

        #region WPF扩展方法

        /// <summary>
        /// 获取视觉元素的DPI缩放比例
        /// </summary>
        /// <param name="element">视觉元素</param>
        /// <returns>DPI缩放比例</returns>
        public static double GetVisualDpiScale(System.Windows.Media.Visual? element)
        {
            if (element == null)
                return DpiScale;

            try
            {
                var presentationSource = PresentationSource.FromVisual(element);
                if (presentationSource != null && presentationSource.CompositionTarget != null)
                {
                    var matrix = presentationSource.CompositionTarget.TransformToDevice;
                    return matrix.M11; // X轴缩放比例
                }
            }
            catch
            {
                // 忽略错误
            }

            return DpiScale;
        }

        /// <summary>
        /// 根据DPI调整字体大小
        /// </summary>
        /// <param name="baseFontSize">基础字体大小</param>
        /// <returns>调整后的字体大小</returns>
        public static double AdjustFontSize(double baseFontSize)
        {
            // 字体大小通常不需要完全按DPI缩放
            // 使用较温和的缩放策略
            if (IsHighDpi)
            {
                // 高DPI环境下，字体大小适度增加
                return baseFontSize * (1.0 + (DpiScale - 1.0) * 0.5);
            }
            return baseFontSize;
        }

        #endregion
    }
}