using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace EchoCL.UI.Converters
{
    /// <summary>
    /// 布尔值到可见性转换器
    /// 将布尔值转换为Visibility枚举值
    /// </summary>
    /// <remarks>
    /// 使用示例：
    /// <code>
    /// &lt;Button Visibility="{Binding IsActive, Converter={StaticResource BooleanToVisibilityConverter}}"/&gt;
    /// </code>
    /// 
    /// 支持反向转换：
    /// <code>
    /// &lt;CheckBox IsChecked="{Binding IsVisible, Converter={StaticResource BooleanToVisibilityConverter}, Mode=TwoWay}"/&gt;
    /// </code>
    /// </remarks>
    public class BooleanToVisibilityConverter : IValueConverter
    {
        /// <summary>
        /// 将布尔值转换为Visibility
        /// </summary>
        /// <param name="value">源值（布尔类型）</param>
        /// <param name="targetType">目标类型</param>
        /// <param name="parameter">转换参数（可选）</param>
        /// <param name="culture">区域性信息</param>
        /// <returns>
        /// true -> Visibility.Visible
        /// false -> Visibility.Collapsed
        /// </returns>
        /// <remarks>
        /// 参数说明：
        /// - "Inverse" 或 "inverse" 或 "!" : 反转结果（true -> Collapsed, false -> Visible）
        /// - "Hidden" 或 "hidden" : 使用 Hidden 代替 Collapsed
        /// </remarks>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // 处理空值
            if (value == null)
            {
                return Visibility.Collapsed;
            }

            // 解析布尔值
            bool boolValue;
            if (value is bool b)
            {
                boolValue = b;
            }
            else if (value is string s)
            {
                if (!bool.TryParse(s, out boolValue))
                {
                    // 尝试处理 "1"/"0" 格式
                    boolValue = s.Equals("1", StringComparison.OrdinalIgnoreCase) ||
                                s.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                                s.Equals("yes", StringComparison.OrdinalIgnoreCase);
                }
            }
            else if (value is int i)
            {
                boolValue = i != 0;
            }
            else
            {
                // 尝试转换为布尔值
                try
                {
                    boolValue = System.Convert.ToBoolean(value, culture);
                }
                catch
                {
                    return Visibility.Collapsed;
                }
            }

            // 处理参数
            string? paramString = parameter?.ToString();
            bool inverse = false;
            bool useHidden = false;

            if (!string.IsNullOrEmpty(paramString))
            {
                // 检查是否反转
                inverse = paramString.Equals("Inverse", StringComparison.OrdinalIgnoreCase) ||
                          paramString.Equals("!", StringComparison.OrdinalIgnoreCase);

                // 检查是否使用 Hidden
                useHidden = paramString.Equals("Hidden", StringComparison.OrdinalIgnoreCase);
            }

            // 应用反转
            if (inverse)
            {
                boolValue = !boolValue;
            }

            // 返回对应的可见性
            if (boolValue)
            {
                return Visibility.Visible;
            }
            else
            {
                return useHidden ? Visibility.Hidden : Visibility.Collapsed;
            }
        }

        /// <summary>
        /// 将Visibility转换回布尔值
        /// </summary>
        /// <param name="value">源值（Visibility类型）</param>
        /// <param name="targetType">目标类型</param>
        /// <param name="parameter">转换参数（可选）</param>
        /// <param name="culture">区域性信息</param>
        /// <returns>
        /// Visibility.Visible -> true
        /// Visibility.Collapsed/Hidden -> false
        /// </returns>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // 处理空值
            if (value == null)
            {
                return false;
            }

            // 解析Visibility值
            if (value is Visibility visibility)
            {
                // 处理参数
                string? paramString = parameter?.ToString();
                bool inverse = false;

                if (!string.IsNullOrEmpty(paramString))
                {
                    inverse = paramString.Equals("Inverse", StringComparison.OrdinalIgnoreCase) ||
                              paramString.Equals("!", StringComparison.OrdinalIgnoreCase);
                }

                bool result = visibility == Visibility.Visible;

                // 应用反转
                if (inverse)
                {
                    result = !result;
                }

                return result;
            }

            return false;
        }
    }

    /// <summary>
    /// 布尔值到可见性转换器（反转版本）
    /// true -> Collapsed, false -> Visible
    /// </summary>
    /// <remarks>
    /// 使用示例：
    /// <code>
    /// &lt;TextBlock Text="加载中..." Visibility="{Binding IsLoaded, Converter={StaticResource InverseBooleanToVisibilityConverter}}"/&gt;
    /// </code>
    /// </remarks>
    public class InverseBooleanToVisibilityConverter : IValueConverter
    {
        /// <summary>
        /// 基础转换器实例
        /// </summary>
        private static readonly BooleanToVisibilityConverter _baseConverter = new BooleanToVisibilityConverter();

        /// <summary>
        /// 将布尔值转换为Visibility（反转）
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return _baseConverter.Convert(value, targetType, "Inverse", culture);
        }

        /// <summary>
        /// 将Visibility转换回布尔值（反转）
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return _baseConverter.ConvertBack(value, targetType, "Inverse", culture);
        }
    }

    /// <summary>
    /// 布尔值到可见性转换器（使用Hidden代替Collapsed）
    /// </summary>
    /// <remarks>
    /// 使用示例：
    /// <code>
    /// &lt;Grid Visibility="{Binding IsActive, Converter={StaticResource BooleanToHiddenConverter}}"/&gt;
    /// </code>
    /// </remarks>
    public class BooleanToHiddenConverter : IValueConverter
    {
        /// <summary>
        /// 基础转换器实例
        /// </summary>
        private static readonly BooleanToVisibilityConverter _baseConverter = new BooleanToVisibilityConverter();

        /// <summary>
        /// 将布尔值转换为Visibility（使用Hidden）
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return _baseConverter.Convert(value, targetType, "Hidden", culture);
        }

        /// <summary>
        /// 将Visibility转换回布尔值
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return _baseConverter.ConvertBack(value, targetType, "Hidden", culture);
        }
    }

    /// <summary>
    /// 多布尔值到可见性转换器
    /// 所有布尔值都为true时才显示
    /// </summary>
    /// <remarks>
    /// 使用示例：
    /// <code>
    /// &lt;Button.Visibility&gt;
    ///     &lt;MultiBinding Converter="{StaticResource MultiBooleanToVisibilityConverter}"&gt;
    ///         &lt;Binding Path="IsLoaded"/&gt;
    ///         &lt;Binding Path="IsEnabled"/&gt;
    ///     &lt;/MultiBinding&gt;
    /// &lt;/Button.Visibility&gt;
    /// </code>
    /// </remarks>
    public class MultiBooleanToVisibilityConverter : IMultiValueConverter
    {
        /// <summary>
        /// 将多个布尔值转换为Visibility
        /// 所有值都为true时返回Visible，否则返回Collapsed
        /// </summary>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length == 0)
            {
                return Visibility.Collapsed;
            }

            // 检查所有值是否都为true
            foreach (var value in values)
            {
                if (value is bool b)
                {
                    if (!b)
                    {
                        return Visibility.Collapsed;
                    }
                }
                else if (value == null || value == DependencyProperty.UnsetValue)
                {
                    return Visibility.Collapsed;
                }
                else
                {
                    // 尝试转换为布尔值
                    try
                    {
                        if (!System.Convert.ToBoolean(value, culture))
                        {
                            return Visibility.Collapsed;
                        }
                    }
                    catch
                    {
                        return Visibility.Collapsed;
                    }
                }
            }

            return Visibility.Visible;
        }

        /// <summary>
        /// 不支持反向转换
        /// </summary>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException("MultiBooleanToVisibilityConverter 不支持反向转换");
        }
    }

    /// <summary>
    /// 任意布尔值到可见性转换器
    /// 任意一个布尔值为true时就显示
    /// </summary>
    /// <remarks>
    /// 使用示例：
    /// <code>
    /// &lt;Button.Visibility&gt;
    ///     &lt;MultiBinding Converter="{StaticResource AnyBooleanToVisibilityConverter}"&gt;
    ///         &lt;Binding Path="HasError"/&gt;
    ///         &lt;Binding Path="HasWarning"/&gt;
    ///     &lt;/MultiBinding&gt;
    /// &lt;/Button.Visibility&gt;
    /// </code>
    /// </remarks>
    public class AnyBooleanToVisibilityConverter : IMultiValueConverter
    {
        /// <summary>
        /// 将多个布尔值转换为Visibility
        /// 任意一个值为true时返回Visible，否则返回Collapsed
        /// </summary>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length == 0)
            {
                return Visibility.Collapsed;
            }

            // 检查是否有任意一个值为true
            foreach (var value in values)
            {
                if (value is bool b)
                {
                    if (b)
                    {
                        return Visibility.Visible;
                    }
                }
                else if (value != null && value != DependencyProperty.UnsetValue)
                {
                    // 尝试转换为布尔值
                    try
                    {
                        if (System.Convert.ToBoolean(value, culture))
                        {
                            return Visibility.Visible;
                        }
                    }
                    catch
                    {
                        // 继续检查下一个值
                    }
                }
            }

            return Visibility.Collapsed;
        }

        /// <summary>
        /// 不支持反向转换
        /// </summary>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException("AnyBooleanToVisibilityConverter 不支持反向转换");
        }
    }
}