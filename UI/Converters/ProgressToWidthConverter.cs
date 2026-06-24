using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace EchoCL.UI.Converters
{
    /// <summary>
    /// 进度值到宽度转换器
    /// 将进度百分比（0-100）转换为实际宽度值
    /// </summary>
    /// <remarks>
    /// 使用示例：
    /// <code>
    /// &lt;Border Width="{Binding Progress, Converter={StaticResource ProgressToWidthConverter}, ConverterParameter=200}"/&gt;
    /// </code>
    /// 
    /// 或者使用 ElementName 绑定容器宽度：
    /// <code>
    /// &lt;Border Width="{Binding Progress, Converter={StaticResource ProgressToWidthConverter}, 
    ///              ConverterParameter=ActualWidth, ElementName=Container}"/&gt;
    /// </code>
    /// </remarks>
    public class ProgressToWidthConverter : IValueConverter
    {
        /// <summary>
        /// 将进度值转换为宽度
        /// </summary>
        /// <param name="value">进度值（0-100）</param>
        /// <param name="targetType">目标类型</param>
        /// <param name="parameter">最大宽度（容器宽度）</param>
        /// <param name="culture">区域性信息</param>
        /// <returns>计算后的宽度值</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // 获取进度值
            double progress = 0;
            if (value is double d)
            {
                progress = d;
            }
            else if (value is int i)
            {
                progress = i;
            }
            else if (value is float f)
            {
                progress = f;
            }
            else if (value is decimal dec)
            {
                progress = (double)dec;
            }
            else if (value != null)
            {
                // 尝试解析字符串
                if (double.TryParse(value.ToString(), NumberStyles.Any, culture, out double result))
                {
                    progress = result;
                }
            }

            // 确保进度在有效范围内
            progress = Math.Max(0, Math.Min(100, progress));

            // 获取最大宽度
            double maxWidth = 100; // 默认宽度

            if (parameter != null)
            {
                // 尝试解析参数
                if (parameter is double maxD)
                {
                    maxWidth = maxD;
                }
                else if (parameter is int maxI)
                {
                    maxWidth = maxI;
                }
                else if (parameter is string paramString)
                {
                    if (double.TryParse(paramString, NumberStyles.Any, culture, out double parsedWidth))
                    {
                        maxWidth = parsedWidth;
                    }
                }
            }

            // 计算实际宽度
            double width = (progress / 100.0) * maxWidth;

            // 确保宽度不为负数
            return Math.Max(0, width);
        }

        /// <summary>
        /// 将宽度转换回进度值
        /// </summary>
        /// <param name="value">宽度值</param>
        /// <param name="targetType">目标类型</param>
        /// <param name="parameter">最大宽度</param>
        /// <param name="culture">区域性信息</param>
        /// <returns>计算后的进度值</returns>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // 获取宽度值
            double width = 0;
            if (value is double d)
            {
                width = d;
            }
            else if (value is int i)
            {
                width = i;
            }
            else if (value != null)
            {
                if (double.TryParse(value.ToString(), NumberStyles.Any, culture, out double result))
                {
                    width = result;
                }
            }

            // 获取最大宽度
            double maxWidth = 100;
            if (parameter != null)
            {
                if (parameter is double maxD)
                {
                    maxWidth = maxD;
                }
                else if (parameter is int maxI)
                {
                    maxWidth = maxI;
                }
                else if (parameter is string paramString)
                {
                    if (double.TryParse(paramString, NumberStyles.Any, culture, out double parsedWidth))
                    {
                        maxWidth = parsedWidth;
                    }
                }
            }

            // 计算进度
            if (maxWidth > 0)
            {
                return (width / maxWidth) * 100.0;
            }

            return 0;
        }
    }

    /// <summary>
    /// 进度值到宽度转换器（支持多参数绑定）
    /// 可以绑定容器的 ActualWidth 作为最大宽度
    /// </summary>
    /// <remarks>
    /// 使用示例：
    /// <code>
    /// &lt;Border.Width&gt;
    ///     &lt;MultiBinding Converter="{StaticResource ProgressToWidthMultiConverter}"&gt;
    ///         &lt;Binding Path="Progress"/&gt;
    ///         &lt;Binding Path="ActualWidth" ElementName="Container"/&gt;
    ///     &lt;/MultiBinding&gt;
    /// &lt;/Border.Width&gt;
    /// </code>
    /// </remarks>
    public class ProgressToWidthMultiConverter : IMultiValueConverter
    {
        /// <summary>
        /// 将进度和最大宽度转换为实际宽度
        /// </summary>
        /// <param name="values">
        /// values[0]: 进度值（0-100）
        /// values[1]: 最大宽度（容器宽度）
        /// </param>
        /// <param name="targetType">目标类型</param>
        /// <param name="parameter">额外参数（可选）</param>
        /// <param name="culture">区域性信息</param>
        /// <returns>计算后的宽度值</returns>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2)
            {
                return 0.0;
            }

            // 获取进度值
            double progress = 0;
            if (values[0] is double d)
            {
                progress = d;
            }
            else if (values[0] is int i)
            {
                progress = i;
            }
            else if (values[0] is float f)
            {
                progress = f;
            }
            else if (values[0] != null && values[0] != DependencyProperty.UnsetValue)
            {
                if (double.TryParse(values[0].ToString(), NumberStyles.Any, culture, out double result))
                {
                    progress = result;
                }
            }

            // 获取最大宽度
            double maxWidth = 100;
            if (values[1] is double maxD)
            {
                maxWidth = maxD;
            }
            else if (values[1] is int maxI)
            {
                maxWidth = maxI;
            }
            else if (values[1] != null && values[1] != DependencyProperty.UnsetValue)
            {
                if (double.TryParse(values[1].ToString(), NumberStyles.Any, culture, out double result))
                {
                    maxWidth = result;
                }
            }

            // 确保进度在有效范围内
            progress = Math.Max(0, Math.Min(100, progress));

            // 计算实际宽度
            double width = (progress / 100.0) * maxWidth;

            return Math.Max(0, width);
        }

        /// <summary>
        /// 不支持反向转换
        /// </summary>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException("ProgressToWidthMultiConverter 不支持反向转换");
        }
    }

    /// <summary>
    /// 进度值到高度转换器
    /// 将进度百分比（0-100）转换为实际高度值
    /// </summary>
    /// <remarks>
    /// 使用示例：
    /// <code>
    /// &lt;Border Height="{Binding Progress, Converter={StaticResource ProgressToHeightConverter}, ConverterParameter=200}"/&gt;
    /// </code>
    /// </remarks>
    public class ProgressToHeightConverter : IValueConverter
    {
        /// <summary>
        /// 将进度值转换为高度
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // 获取进度值
            double progress = 0;
            if (value is double d)
            {
                progress = d;
            }
            else if (value is int i)
            {
                progress = i;
            }
            else if (value != null)
            {
                if (double.TryParse(value.ToString(), NumberStyles.Any, culture, out double result))
                {
                    progress = result;
                }
            }

            // 确保进度在有效范围内
            progress = Math.Max(0, Math.Min(100, progress));

            // 获取最大高度
            double maxHeight = 100;
            if (parameter != null)
            {
                if (parameter is double maxD)
                {
                    maxHeight = maxD;
                }
                else if (parameter is int maxI)
                {
                    maxHeight = maxI;
                }
                else if (parameter is string paramString)
                {
                    if (double.TryParse(paramString, NumberStyles.Any, culture, out double parsedHeight))
                    {
                        maxHeight = parsedHeight;
                    }
                }
            }

            // 计算实际高度
            double height = (progress / 100.0) * maxHeight;

            return Math.Max(0, height);
        }

        /// <summary>
        /// 将高度转换回进度值
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // 获取高度值
            double height = 0;
            if (value is double d)
            {
                height = d;
            }
            else if (value is int i)
            {
                height = i;
            }
            else if (value != null)
            {
                if (double.TryParse(value.ToString(), NumberStyles.Any, culture, out double result))
                {
                    height = result;
                }
            }

            // 获取最大高度
            double maxHeight = 100;
            if (parameter != null)
            {
                if (parameter is double maxD)
                {
                    maxHeight = maxD;
                }
                else if (parameter is int maxI)
                {
                    maxHeight = maxI;
                }
                else if (parameter is string paramString)
                {
                    if (double.TryParse(paramString, NumberStyles.Any, culture, out double parsedHeight))
                    {
                        maxHeight = parsedHeight;
                    }
                }
            }

            // 计算进度
            if (maxHeight > 0)
            {
                return (height / maxHeight) * 100.0;
            }

            return 0;
        }
    }

    /// <summary>
    /// 进度值到边距转换器
    /// 根据进度值调整元素的左边距（用于从右到左的进度条）
    /// </summary>
    /// <remarks>
    /// 使用示例：
    /// <code>
    /// &lt;Border Margin="{Binding Progress, Converter={StaticResource ProgressToMarginConverter}, ConverterParameter=200}"/&gt;
    /// </code>
    /// </remarks>
    public class ProgressToMarginConverter : IValueConverter
    {
        /// <summary>
        /// 将进度值转换为左边距
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // 获取进度值
            double progress = 0;
            if (value is double d)
            {
                progress = d;
            }
            else if (value is int i)
            {
                progress = i;
            }
            else if (value != null)
            {
                if (double.TryParse(value.ToString(), NumberStyles.Any, culture, out double result))
                {
                    progress = result;
                }
            }

            // 确保进度在有效范围内
            progress = Math.Max(0, Math.Min(100, progress));

            // 获取最大宽度
            double maxWidth = 100;
            if (parameter != null)
            {
                if (parameter is double maxD)
                {
                    maxWidth = maxD;
                }
                else if (parameter is int maxI)
                {
                    maxWidth = maxI;
                }
                else if (parameter is string paramString)
                {
                    if (double.TryParse(paramString, NumberStyles.Any, culture, out double parsedWidth))
                    {
                        maxWidth = parsedWidth;
                    }
                }
            }

            // 计算左边距
            double leftMargin = (progress / 100.0) * maxWidth;

            return new Thickness(leftMargin, 0, 0, 0);
        }

        /// <summary>
        /// 将左边距转换回进度值
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Thickness thickness)
            {
                // 获取最大宽度
                double maxWidth = 100;
                if (parameter != null)
                {
                    if (parameter is double maxD)
                    {
                        maxWidth = maxD;
                    }
                    else if (parameter is int maxI)
                    {
                        maxWidth = maxI;
                    }
                    else if (parameter is string paramString)
                    {
                        if (double.TryParse(paramString, NumberStyles.Any, culture, out double parsedWidth))
                        {
                            maxWidth = parsedWidth;
                        }
                    }
                }

                // 计算进度
                if (maxWidth > 0)
                {
                    return (thickness.Left / maxWidth) * 100.0;
                }
            }

            return 0;
        }
    }
}