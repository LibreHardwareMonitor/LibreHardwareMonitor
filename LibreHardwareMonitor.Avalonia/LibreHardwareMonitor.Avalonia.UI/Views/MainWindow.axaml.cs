// SPDX-License-Identifier: MPL-2.0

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
    /// Creates a window with sample data in design mode or default settings at runtime.
    /// </summary>
    public MainWindow()
        : this(Design.IsDesignMode ? MainWindowDesignData.MainWindow : new MainWindowViewModel())
    {
    }

    /// <summary>
    /// Assigns the data context. Loads the window XAML.
    /// </summary>
    /// <param name="viewModel">The main window view model.</param>
    /// <exception cref="ArgumentNullException"><paramref name="viewModel"/> is null.</exception>
    public MainWindow(MainWindowViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        DataContext = viewModel;
        AvaloniaXamlLoader.Load(this);
    }
}
