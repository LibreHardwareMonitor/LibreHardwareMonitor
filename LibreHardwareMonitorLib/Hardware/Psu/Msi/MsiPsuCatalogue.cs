// SPDX-License-Identifier: MPL-2.0
// Adapted from: https://github.com/Blacktempel/BlackSharp.Hardware/tree/master/BlackSharp.Hardware.PSU

using System;

namespace LibreHardwareMonitor.Hardware.Psu.Msi;

/// <summary>
/// Identifies supported MSI power supplies and their telemetry layouts.
/// </summary>
internal static class MsiPsuCatalogue
{
    /// <summary>
    /// Identifies MSI's USB vendor.
    /// </summary>
    internal const int VendorID = 0x0DB0;

    /// <summary>
    /// Identifies the MEG Ai1300P.
    /// </summary>
    internal const int Ai1300PProductID = 0x56D4;

    /// <summary>
    /// Identifies the MEG Ai1000P.
    /// </summary>
    internal const int Ai1000PProductID = 0xE749;

    /// <summary>
    /// Identifies the MPG Ai1600TS.
    /// </summary>
    internal const int Ai1600TSProductID = 0x808C;

    /// <summary>
    /// Identifies the MPG Ai1300TS.
    /// </summary>
    internal const int Ai1300TSProductID = 0xAA6F;

    /// <summary>
    /// Checks the MSI product identifier against the supported device catalogue.
    /// </summary>
    /// <param name="productID">The USB product identifier.</param>
    /// <returns>Whether the product is supported.</returns>
    internal static bool IsSupported(int productID)
    {
        return productID is Ai1300PProductID or Ai1000PProductID or Ai1600TSProductID or Ai1300TSProductID;
    }

    /// <summary>
    /// Selects the telemetry layout using the product identifier and reported model.
    /// </summary>
    /// <param name="productID">The USB product identifier.</param>
    /// <param name="model">The model returned by the PSU, or <see langword="null"/>.</param>
    /// <returns>The recognized layout, or <see langword="null"/> when its identity is unresolved.</returns>
    internal static MsiPsuVariant? ResolveVariant(int productID, string model)
    {
        if (!IsSupported(productID))
        {
            return null;
        }

        if (productID is Ai1600TSProductID or Ai1300TSProductID)
        {
            return MsiPsuVariant.TS;
        }

        if (!string.IsNullOrWhiteSpace(model))
        {
            if (model.IndexOf("AI1600TS", StringComparison.OrdinalIgnoreCase) >= 0 ||
                model.IndexOf("AI1300TS", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return MsiPsuVariant.TS;
            }

            if (model.IndexOf("AI1600T", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return MsiPsuVariant.Ai1600T;
            }

            if (model.IndexOf("AI1300P", StringComparison.OrdinalIgnoreCase) >= 0 ||
                model.IndexOf("AI1000P", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return MsiPsuVariant.Standard;
            }
        }

        return productID is Ai1300PProductID or Ai1000PProductID ? MsiPsuVariant.Standard : null;
    }

    /// <summary>
    /// Returns a model label for devices whose model request failed.
    /// </summary>
    /// <param name="productID">The USB product identifier.</param>
    /// <returns>The known model label, or a generic MSI PSU label.</returns>
    internal static string GetModelName(int productID)
    {
        return productID switch
        {
            Ai1300PProductID => "MEG Ai1300P",
            Ai1000PProductID => "MEG Ai1000P",
            Ai1600TSProductID => "MPG Ai1600TS",
            Ai1300TSProductID => "MPG Ai1300TS",
            _ => "PSU"
        };
    }
}
