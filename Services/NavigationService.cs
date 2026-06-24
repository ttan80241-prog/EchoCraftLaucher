using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using EchoCL.Models;
using EchoCL.UI.Pages;

namespace EchoCL.Services;

public interface INavigationService
{
    void NavigateTo<TViewModel>() where TViewModel : class;
    void NavigateTo<TViewModel>(object parameter) where TViewModel : class;
    void GoBack();
    bool CanGoBack { get; }
    event Action<object>? Navigated;
}

public class NavigationService : INavigationService
{
    private readonly Frame _frame;
    private readonly IServiceProvider _serviceProvider;
    private readonly Stack<object> _navigationStack = new();

    public bool CanGoBack => _navigationStack.Count > 0;

    public event Action<object>? Navigated;

    public NavigationService(Frame frame, IServiceProvider serviceProvider)
    {
        _frame = frame;
        _serviceProvider = serviceProvider;
    }

    public void NavigateTo<TViewModel>() where TViewModel : class
    {
        var viewModel = _serviceProvider.GetService<TViewModel>();
        if (viewModel == null) return;

        var view = FindViewForViewModel<TViewModel>();
        if (view == null) return;

        if (view is FrameworkElement fe)
        {
            fe.DataContext = viewModel;
        }

        _navigationStack.Push(viewModel);
        _frame.Navigate(view);
        Navigated?.Invoke(viewModel);
    }

    public void NavigateTo<TViewModel>(object parameter) where TViewModel : class
    {
        var view = FindViewForViewModel<TViewModel>();
        if (view == null) return;

        if (view is ResourceDetailPage detailPage && parameter is ResourceItem resource)
        {
            detailPage.LoadResource(resource);
        }
        else
        {
            var viewModel = _serviceProvider.GetService<TViewModel>();
            if (viewModel == null) return;

            if (viewModel is INavigationAware navigationAware)
            {
                navigationAware.OnNavigatedTo(parameter);
            }

            if (view is FrameworkElement fe)
            {
                fe.DataContext = viewModel;
            }
        }

        _navigationStack.Push(view ?? parameter);
        _frame.Navigate(view);
        Navigated?.Invoke(view ?? parameter);
    }

    public void GoBack()
    {
        if (_navigationStack.Count <= 1) return;

        _navigationStack.Pop();
        var previousViewModel = _navigationStack.Peek();

        var view = FindViewForViewModelType(previousViewModel.GetType());
        if (view is FrameworkElement fe)
        {
            fe.DataContext = previousViewModel;
        }

        _frame.Navigate(view);
        Navigated?.Invoke(previousViewModel);
    }

    private object? FindViewForViewModel<TViewModel>()
    {
        var viewModelType = typeof(TViewModel);
        return FindViewForViewModelType(viewModelType);
    }

    private object? FindViewForViewModelType(Type viewModelType)
    {
        try
        {
            var viewTypeName = viewModelType.FullName
                ?.Replace("ViewModels", "UI.Pages")
                .Replace("ViewModel", "Page");

            if (string.IsNullOrEmpty(viewTypeName)) return null;

            var viewType = viewModelType.Assembly.GetType(viewTypeName);
            if (viewType == null) return null;

            return Activator.CreateInstance(viewType);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to create view: {ex.Message}");
            return null;
        }
    }
}

public interface INavigationAware
{
    void OnNavigatedTo(object parameter);
    void OnNavigatedFrom();
}
