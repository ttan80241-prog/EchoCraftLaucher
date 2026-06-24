using System.Windows;
using System.Windows.Threading;

namespace EchoCL.Helpers;

public static class DispatcherHelper
{
    public static Dispatcher UiDispatcher { get; private set; } = null!;

    public static void Initialize()
    {
        UiDispatcher = Application.Current.Dispatcher;
    }

    public static async Task RunOnUiAsync(Action action, DispatcherPriority priority = DispatcherPriority.Normal)
    {
        if (UiDispatcher.CheckAccess())
            action();
        else
            await UiDispatcher.InvokeAsync(action, priority);
    }

    public static void RunOnUiSync(Action action, DispatcherPriority priority = DispatcherPriority.Normal)
    {
        if (UiDispatcher.CheckAccess())
            action();
        else
            UiDispatcher.Invoke(action, priority);
    }

    public static async Task<T> RunOnUiAsync<T>(Func<T> func, DispatcherPriority priority = DispatcherPriority.Normal)
    {
        if (UiDispatcher.CheckAccess())
            return func();
        else
            return await UiDispatcher.InvokeAsync(func, priority);
    }
}
