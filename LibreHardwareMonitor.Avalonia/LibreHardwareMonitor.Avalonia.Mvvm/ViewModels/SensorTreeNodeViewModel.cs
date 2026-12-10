// SPDX-License-Identifier: MPL-2.0

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LibreHardwareMonitor.Avalonia.Monitoring.Services;
using LibreHardwareMonitor.Avalonia.Mvvm.Formatting;
using LibreHardwareMonitor.Avalonia.Mvvm.Services;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// Presents one computer, hardware, category or sensor node in the grid.
/// </summary>
public sealed class SensorTreeNodeViewModel : ObservableObject
{
    /// <summary>
    /// Holds the shared expansion and formatting state used to reconcile the tree.
    /// </summary>
    private readonly SensorTreeReconciler _tree;

    private string _name;
    private string _iconName;

    private string _value;
    private string _min;
    private string _max;

    private bool _isExpanded;

    /// <summary>
    /// Initializes the node from a captured sensor tree snapshot.
    /// </summary>
    /// <param name="snapshot">The initial node state.</param>
    /// <param name="tree">The reconciler for this node and its children.</param>
    internal SensorTreeNodeViewModel(SensorTreeNodeSnapshot snapshot, SensorTreeReconciler tree)
    {
        _tree = tree;

        Identifier = snapshot.Identifier;
        Kind = snapshot.Kind;

        _isExpanded = _tree.GetExpansion(snapshot);

        Update(snapshot);
    }

    /// <summary>
    /// Gets the stable identifier used to reconcile sensor updates.
    /// </summary>
    public string Identifier { get; }

    /// <summary>
    /// Gets the node's role in the sensor tree.
    /// </summary>
    public SensorTreeNodeKind Kind { get; }

    /// <summary>
    /// Gets the child hardware, categories, or sensors.
    /// </summary>
    public ObservableCollection<SensorTreeNodeViewModel> Children { get; } = new();

    /// <summary>
    /// Gets or sets whether the node is expanded in the grid.
    /// </summary>
    /// <remarks>Empty nodes keep their stored expansion preference.
    /// Changes to other non-sensor nodes update the stored flag.</remarks>
    public bool IsExpanded
    {
        get { return Children.Count > 0 && _isExpanded; }

        set
        {
            if (Children.Count == 0)
                return;

            if (SetProperty(ref _isExpanded, value) && Kind != SensorTreeNodeKind.Sensor)
                _tree.SetExpansion(Identifier, value);
        }
    }

    /// <summary>
    /// Gets the name displayed for this node.
    /// </summary>
    public string Name
    {
        get { return _name; }
        private set { SetProperty(ref _name, value); }
    }

    /// <summary>
    /// Gets the icon asset name for this node.
    /// </summary>
    public string IconName
    {
        get { return _iconName; }
        private set { SetProperty(ref _iconName, value); }
    }

    /// <summary>
    /// Gets the formatted current sensor value.
    /// </summary>
    public string Value
    {
        get { return _value; }
        private set { SetProperty(ref _value, value); }
    }

    /// <summary>
    /// Gets the formatted minimum sensor value.
    /// </summary>
    public string Min
    {
        get { return _min; }
        private set { SetProperty(ref _min, value); }
    }

    /// <summary>
    /// Gets the formatted maximum sensor value.
    /// </summary>
    public string Max
    {
        get { return _max; }
        private set { SetProperty(ref _max, value); }
    }

    /// <summary>
    /// Updates the node and reconciles its children from a new snapshot.
    /// </summary>
    /// <param name="snapshot">The latest node state.</param>
    internal void Update(SensorTreeNodeSnapshot snapshot)
    {
        Name = Kind == SensorTreeNodeKind.Category && snapshot.SensorType is { } sensorType
            ? SensorCategoryName.GetName(sensorType)
            : snapshot.Name;

        IconName = SensorIconName.GetName(snapshot);

        // Format readings for sensor nodes.
        if (Kind == SensorTreeNodeKind.Sensor)
        {
            Value = SensorValueFormatter.Format(snapshot.SensorType, snapshot.Value, _tree.TemperatureUnit);
            Min = SensorValueFormatter.Format(snapshot.SensorType, snapshot.Min, _tree.TemperatureUnit);
            Max = SensorValueFormatter.Format(snapshot.SensorType, snapshot.Max, _tree.TemperatureUnit);
        }
        else
        {
            Value = string.Empty;
            Min = string.Empty;
            Max = string.Empty;
        }

        // Refresh the expansion binding when the child collection becomes empty or gains its first child.
        bool wasExpanded = IsExpanded;
        _tree.Reconcile(Children, snapshot.Children);

        if (IsExpanded != wasExpanded)
            OnPropertyChanged(nameof(IsExpanded));
    }
}
