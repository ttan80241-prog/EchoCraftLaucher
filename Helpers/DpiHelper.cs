using System.Windows;
using System.Windows.Media;

namespace EchoCL.Helpers;

public static class DpiHelper
{
    private static Matrix _transformToDevice;
    private static Matrix _transformToDip;

    public static double DpiScaleX { get; private set; } = 1.0;
    public static double DpiScaleY { get; private set; } = 1.0;

    static DpiHelper()
    {
        try
        {
            var dpi = GetDpi();
            DpiScaleX = dpi.x / 96.0;
            DpiScaleY = dpi.y / 96.0;

            _transformToDevice = Matrix.Identity;
            _transformToDevice.Scale(dpi.x / 96.0, dpi.y / 96.0);

            _transformToDip = Matrix.Identity;
            _transformToDip.Scale(96.0 / dpi.x, 96.0 / dpi.y);
        }
        catch
        {
            DpiScaleX = 1.0;
            DpiScaleY = 1.0;
            _transformToDevice = Matrix.Identity;
            _transformToDip = Matrix.Identity;
        }
    }

    private static (double x, double y) GetDpi()
    {
        try
        {
            var source = PresentationSource.FromVisual(Application.Current.MainWindow ?? new UIElement());
            if (source?.CompositionTarget != null)
            {
                return (
                    96.0 * source.CompositionTarget.TransformToDevice.M11,
                    96.0 * source.CompositionTarget.TransformToDevice.M22
                );
            }
        }
        catch { }

        return (96.0, 96.0);
    }

    public static double LogicalToDeviceUnitsX(double x) => x * DpiScaleX;
    public static double LogicalToDeviceUnitsY(double y) => y * DpiScaleY;
    public static double DeviceToLogicalUnitsX(double x) => x / DpiScaleX;
    public static double DeviceToLogicalUnitsY(double y) => y / DpiScaleY;

    public static Size LogicalToDeviceUnits(Size size)
    {
        return new Size(LogicalToDeviceUnitsX(size.Width), LogicalToDeviceUnitsY(size.Height));
    }

    public static Size DeviceToLogicalUnits(Size size)
    {
        return new Size(DeviceToLogicalUnitsX(size.Width), DeviceToLogicalUnitsY(size.Height));
    }
}
