// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using BlackSharp.UI.Avalonia.Controls;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;
using LibreHardwareMonitor.Avalonia.UI.MockData;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Presents hardware and sensors in a hierarchical data grid.
/// </summary>
public sealed partial class MainWindow : DecoratedWindow
{
    /// <summary>
    /// Defines the <see cref="MinimizeOnClose"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> MinimizeOnCloseProperty =
        AvaloniaProperty.Register<MainWindow, bool>(nameof(MinimizeOnClose));

    /// <summary>
    /// Loads the window XAML. Assigns sample data in design mode.
    /// </summary>
    public MainWindow()
    {
        AvaloniaXamlLoader.Load(this);

        if (Design.IsDesignMode)
        {
            DataContext = MainWindowDesignData.MainWindow;
        }
    }

    /// <summary>
    /// Initializes the window.
    /// </summary>
    /// <param name="viewModel">The view model assigned to the data context.</param>
    public MainWindow(MainWindowViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }

    /// <summary>
    /// Gets or sets whether a request to close the window minimizes it.
    /// </summary>
    public bool MinimizeOnClose
    {
        get => GetValue(MinimizeOnCloseProperty);
        set => SetValue(MinimizeOnCloseProperty, value);
    }

    /// <summary>
    /// Raises the closing event.
    /// </summary>
    /// <param name="e">The close request and its cancellation state.</param>
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);

        if (!e.Cancel && MinimizeOnClose && e.CloseReason == WindowCloseReason.WindowClosing)
        {
            e.Cancel = true;
            WindowState = WindowState.Minimized;
        }
    }
}
