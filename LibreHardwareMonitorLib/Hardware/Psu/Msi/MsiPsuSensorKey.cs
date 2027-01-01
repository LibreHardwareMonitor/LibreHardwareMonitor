// SPDX-License-Identifier: MPL-2.0

using System;

namespace LibreHardwareMonitor.Hardware.Psu.Msi;

/// <summary>
/// Identifies a measurement kind and its rail, connector or pin index.
/// </summary>
internal readonly struct MsiPsuSensorKey : IEquatable<MsiPsuSensorKey>
{
    /// <summary>
    /// Initializes a measurement key.
    /// </summary>
    /// <param name="kind">The measurement kind.</param>
    /// <param name="index">The zero-based channel index. Scalar measurements use zero.</param>
    public MsiPsuSensorKey(MsiPsuSensorKind kind, int index = 0)
    {
        Kind = kind;
        Index = index;
    }

    /// <summary>
    /// Gets the measurement kind.
    /// </summary>
    public MsiPsuSensorKind Kind { get; }

    /// <summary>
    /// Gets the zero-based channel index.
    /// </summary>
    public int Index { get; }

    /// <summary>
    /// Compares the measurement kind and channel index of two keys.
    /// </summary>
    /// <param name="left">The first key.</param>
    /// <param name="right">The second key.</param>
    /// <returns>Whether both keys identify the same measurement.</returns>
    public static bool operator ==(MsiPsuSensorKey left, MsiPsuSensorKey right) => left.Equals(right);

    /// <summary>
    /// Compares two keys for different measurement kinds or channel indices.
    /// </summary>
    /// <param name="left">The first key.</param>
    /// <param name="right">The second key.</param>
    /// <returns>Whether the keys identify different measurements.</returns>
    public static bool operator !=(MsiPsuSensorKey left, MsiPsuSensorKey right) => !left.Equals(right);

    /// <inheritdoc />
    public bool Equals(MsiPsuSensorKey other) => Kind == other.Kind && Index == other.Index;

    /// <inheritdoc />
    public override bool Equals(object obj) => obj is MsiPsuSensorKey other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => unchecked(((int)Kind * 397) ^ Index);
}
