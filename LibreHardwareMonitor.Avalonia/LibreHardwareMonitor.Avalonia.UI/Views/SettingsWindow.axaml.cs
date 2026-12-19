// SPDX-License-Identifier: MPL-2.0

using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using BlackSharp.UI.Avalonia.Controls;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;
using LibreHardwareMonitor.Avalonia.UI.MockData;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Displays the editable settings draft.
/// </summary>
public sealed partial class SettingsWindow : DecoratedWindow
{
    /// <summary>
    /// The view model that supplies the settings draft.
    /// </summary>
    private readonly SettingsWindowViewModel _viewModel;

    /// <summary>
    /// The focused element captured at the start of an asynchronous submission.
    /// </summary>
    private InputElement _submissionFocus;

    /// <summary>
    /// Loads the settings window XAML.
    /// </summary>
    public SettingsWindow()
    {
        AvaloniaXamlLoader.Load(this);

        if (Design.IsDesignMode)
        {
            DataContext = SettingsWindowDesignData.SettingsWindow;
        }
    }

    /// <summary>
    /// Initializes the window with the supplied view model.
    /// </summary>
    /// <param name="viewModel">The settings view model. The value must be non-null.</param>
    public SettingsWindow(SettingsWindowViewModel viewModel)
        : this()
    {
        _viewModel = viewModel;
        DataContext = viewModel;

        viewModel.CloseRequested += Close;
        viewModel.PropertyChanging += OnSubmissionStateChanging;
        viewModel.PropertyChanged += OnSubmissionStateChanged;
    }

    /// <summary>
    /// Cancels a close request during submission.
    /// Allows the operating system to close the dialog during shutdown.
    /// </summary>
    /// <param name="e">The closing event data.</param>
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);

        if (_viewModel?.IsBusy == true && e.CloseReason != WindowCloseReason.OSShutdown)
        {
            e.Cancel = true;
        }
    }

    /// <summary>
    /// Unsubscribes from the view model. Clears the focus captured during submission.
    /// </summary>
    /// <param name="e">The closed event data.</param>
    protected override void OnClosed(EventArgs e)
    {
        if (_viewModel != null)
        {
            _viewModel.CloseRequested -= Close;
            _viewModel.PropertyChanging -= OnSubmissionStateChanging;
            _viewModel.PropertyChanged -= OnSubmissionStateChanged;
        }

        _submissionFocus = null;

        base.OnClosed(e);
    }

    /// <summary>
    /// Captures the focused element when the dialog is about to become busy.
    /// </summary>
    /// <param name="sender">The settings view model.</param>
    /// <param name="e">The property that is about to change.</param>
    private void OnSubmissionStateChanging(object sender, PropertyChangingEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsWindowViewModel.IsBusy) && !_viewModel.IsBusy)
        {
            _submissionFocus = FocusManager?.GetFocusedElement() as InputElement;
        }
    }

    /// <summary>
    /// Schedules focus restoration when submission finishes.
    /// </summary>
    /// <param name="sender">The settings view model.</param>
    /// <param name="e">The property that changed.</param>
    private void OnSubmissionStateChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SettingsWindowViewModel.IsBusy) || _viewModel.IsBusy || _submissionFocus == null)
            return;

        var element = _submissionFocus;
        _submissionFocus = null;

        // Let the enabled state bindings update before restoring keyboard focus.
        Dispatcher.UIThread.Post(() =>
        {
            if (IsActive && IsVisible && !_viewModel.IsBusy && FocusManager?.GetFocusedElement() == null &&
                element.IsEffectivelyEnabled && element.IsEffectivelyVisible && TopLevel.GetTopLevel(element) == this)
            {
                element.Focus(NavigationMethod.Tab);
            }
        });
    }
}
