// SPDX-License-Identifier: MPL-2.0

using System.Collections.ObjectModel;
using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Services;

/// <summary>
/// Reconciles a visible sensor tree with the latest monitoring snapshot.
/// </summary>
internal sealed class SensorTreeReconciler
{
    /// <summary>
    /// Stores expansion flags by node identifier.
    /// </summary>
    private readonly Dictionary<string, bool> _expansion;

    /// <summary>
    /// Initializes a reconciler with a copy of the supplied expansion flags.
    /// </summary>
    /// <param name="expansion">The initial flags by node identifier. A null map starts empty.</param>
    public SensorTreeReconciler(IReadOnlyDictionary<string, bool> expansion)
    {
        _expansion = expansion == null
            ? new Dictionary<string, bool>(StringComparer.Ordinal)
            : new Dictionary<string, bool>(expansion, StringComparer.Ordinal);
    }

    /// <summary>
    /// Occurs when an expansion flag is stored. Supplies the node identifier and expansion flag.
    /// </summary>
    public event Action<string, bool> ExpansionChanged;

    /// <summary>
    /// Gets or sets the unit used to format temperature readings.
    /// </summary>
    public TemperatureUnit TemperatureUnit { get; set; }

    /// <summary>
    /// Gets the stored or default expansion flag for a snapshot node.
    /// </summary>
    /// <param name="snapshot">The node snapshot to look up by identifier.</param>
    /// <returns>The stored flag if present. Computer nodes default to expanded. Other nodes default to collapsed.</returns>
    public bool GetExpansion(SensorTreeNodeSnapshot snapshot)
    {
        return _expansion.TryGetValue(snapshot.Identifier, out bool isExpanded)
            ? isExpanded
            : snapshot.Kind == SensorTreeNodeKind.Computer;
    }

    /// <summary>
    /// Stores an expansion flag and publishes the change.
    /// </summary>
    /// <param name="identifier">The stable identifier of the node.</param>
    /// <param name="isExpanded">Whether the node is expanded.</param>
    /// <exception cref="ArgumentNullException"><paramref name="identifier"/> is <see langword="null"/>.</exception>
    public void SetExpansion(string identifier, bool isExpanded)
    {
        _expansion[identifier] = isExpanded;

        ExpansionChanged?.Invoke(identifier, isExpanded);
    }

    /// <summary>
    /// Updates, inserts, moves, or removes nodes to match the latest snapshot order.
    /// </summary>
    /// <param name="nodes">The existing visible nodes.</param>
    /// <param name="snapshots">The latest snapshot nodes.</param>
    public void Reconcile(ObservableCollection<SensorTreeNodeViewModel> nodes,
        IReadOnlyList<SensorTreeNodeSnapshot> snapshots)
    {
        // Reconcile the nodes with the snapshots
        for (int index = 0; index < snapshots.Count; ++index)
        {
            SensorTreeNodeSnapshot snapshot = snapshots[index];
            int existingIndex = -1;

            // Find the existing node with the same identifier
            for (int current = index; current < nodes.Count; ++current)
            {
                if (nodes[current].Identifier == snapshot.Identifier)
                {
                    existingIndex = current;
                    break;
                }
            }

            if (existingIndex < 0)
            {
                nodes.Insert(index, new SensorTreeNodeViewModel(snapshot, this));
            }
            else
            {
                if (existingIndex != index)
                {
                    nodes.Move(existingIndex, index);
                }

                nodes[index].Update(snapshot);
            }
        }

        // Remove any extra nodes that are no longer present in the snapshots
        while (nodes.Count > snapshots.Count)
        {
            nodes.RemoveAt(nodes.Count - 1);
        }
    }
}
