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
}
