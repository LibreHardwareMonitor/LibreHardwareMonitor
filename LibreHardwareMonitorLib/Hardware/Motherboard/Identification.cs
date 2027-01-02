// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// Partial Copyright (C) Michael Möller <mmoeller@openhardwaremonitor.org> and Contributors.
// All Rights Reserved.

using System;

namespace LibreHardwareMonitor.Hardware.Motherboard;

internal class Identification
{
    public static Manufacturer GetManufacturer(string name)
    {
        switch (name)
        {
            case var _ when name.IndexOf("abit.com.tw", StringComparison.OrdinalIgnoreCase) > -1:
                return Manufacturer.Acer;
            case var _ when name.StartsWith("Acer", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Acer;
            case var _ when name.StartsWith("AMD", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.AMD;
            case var _ when name.Equals("Alienware", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Alienware;
            case var _ when name.StartsWith("AOpen", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.AOpen;
            case var _ when name.StartsWith("Apple", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Apple;
            case var _ when name.Equals("ASRock", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.ASRock;
            case var _ when name.StartsWith("ASUSTeK", StringComparison.OrdinalIgnoreCase):
            case var _ when name.StartsWith("ASUS ", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.ASUS;
            case var _ when name.StartsWith("Biostar", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Biostar;
            case var _ when name.StartsWith("Clevo", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Clevo;
            case var _ when name.StartsWith("Dell", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Dell;
            case var _ when name.Equals("DFI", StringComparison.OrdinalIgnoreCase):
            case var _ when name.StartsWith("DFI Inc", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.DFI;
            case var _ when name.Equals("ECS", StringComparison.OrdinalIgnoreCase):
            case var _ when name.StartsWith("ELITEGROUP", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.ECS;
            case var _ when name.Equals("EPoX COMPUTER CO., LTD", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.EPoX;
            case var _ when name.StartsWith("EVGA", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.EVGA;
            case var _ when name.Equals("FIC", StringComparison.OrdinalIgnoreCase):
            case var _ when name.StartsWith("First International Computer", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.FIC;
            case var _ when name.Equals("Foxconn", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Foxconn;
            case var _ when name.StartsWith("Framework", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Framework;
            case var _ when name.StartsWith("Fujitsu", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Fujitsu;
            case var _ when name.StartsWith("Gigabyte", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Gigabyte;
            case var _ when name.StartsWith("Hewlett-Packard", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("HP", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.HP;
            case var _ when name.Equals("IBM", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.IBM;
            case var _ when name.Equals("Intel", StringComparison.OrdinalIgnoreCase):
            case var _ when name.StartsWith("Intel Corp", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Intel;
            case var _ when name.StartsWith("Jetway", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Jetway;
            case var _ when name.StartsWith("Lenovo", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Lenovo;
            case var _ when name.Equals("LattePanda", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.LattePanda;
            case var _ when name.StartsWith("Medion", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Medion;
            case var _ when name.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Microsoft;
            case var _ when name.StartsWith("Micro-Star International", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("MSI", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.MSI;
            case var _ when name.StartsWith("NEC ", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("NEC", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.NEC;
            case var _ when name.StartsWith("Pegatron", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Pegatron;
            case var _ when name.StartsWith("Samsung", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Samsung;
            case var _ when name.StartsWith("Sapphire", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Sapphire;
            case var _ when name.StartsWith("Shuttle", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Shuttle;
            case var _ when name.StartsWith("Sony", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Sony;
            case var _ when name.StartsWith("Supermicro", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Supermicro;
            case var _ when name.StartsWith("Toshiba", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Toshiba;
            case var _ when name.Equals("XFX", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.XFX;
            case var _ when name.StartsWith("Zotac", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Zotac;
            case var _ when name.Equals("To be filled by O.E.M.", StringComparison.OrdinalIgnoreCase):
                return Manufacturer.Unknown;
            default:
                return Manufacturer.Unknown;
        }
    }

    public static Model GetModel(string name)
    {
        switch (name)
        {
            case var _ when name.Equals("TUF GAMING B850-BTF WIFI W", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B850_BTF_WIFI_W;
            case var _ when name.Equals("TUF GAMING A620M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_A620M_PLUS;
            case var _ when name.Equals("TUF GAMING B850M-PLUS II", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B850M_PLUS_II;
            case var _ when name.Equals("TUF GAMING X870-PRO WIFI7 W NEO", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_X870_PRO_WIFI7_W_NEO;
            case var _ when name.Equals("MPG Z390 GAMING EDGE AC (MS-7B17)", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_GAMING_EDGE_AC;
            case var _ when name.Equals("X870 AORUS ELITE WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.X870_AORUS_ELITE_WIFI7;
            case var _ when name.Equals("X870 AORUS ELITE WIFI7 ICE", StringComparison.OrdinalIgnoreCase):
                return Model.X870_AORUS_ELITE_WIFI7_ICE;
            case var _ when name.Equals("880GMH/USB3", StringComparison.OrdinalIgnoreCase):
                return Model._880GMH_USB3;
            case var _ when name.Equals("B85M-DGS", StringComparison.OrdinalIgnoreCase):
                return Model.B85M_DGS;
            case var _ when name.Equals("ASRock AOD790GX/128M", StringComparison.OrdinalIgnoreCase):
                return Model.AOD790GX_128M;
            case var _ when name.Equals("AB350 Pro4", StringComparison.OrdinalIgnoreCase):
                return Model.AB350_Pro4;
            case var _ when name.Equals("AB350M Pro4", StringComparison.OrdinalIgnoreCase):
                return Model.AB350M_Pro4;
            case var _ when name.Equals("AB350M", StringComparison.OrdinalIgnoreCase):
                return Model.AB350M;
            case var _ when name.Equals("B450 Steel Legend", StringComparison.OrdinalIgnoreCase):
                return Model.B450_Steel_Legend;
            case var _ when name.Equals("B450M Steel Legend", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_Steel_Legend;
            case var _ when name.Equals("B450 Pro4", StringComparison.OrdinalIgnoreCase):
                return Model.B450_Pro4;
            case var _ when name.Equals("B450M Pro4", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_Pro4;
            case var _ when name.Equals("B450M Pro4 R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_Pro4_R2_0;
            case var _ when name.Equals("B550M Pro4", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_Pro4;
            case var _ when name.Equals("Fatal1ty AB350 Gaming K4", StringComparison.OrdinalIgnoreCase):
                return Model.Fatal1ty_AB350_Gaming_K4;
            case var _ when name.Equals("AB350M-HDV", StringComparison.OrdinalIgnoreCase):
                return Model.AB350M_HDV;
            case var _ when name.Equals("X399 Phantom Gaming 6", StringComparison.OrdinalIgnoreCase):
                return Model.X399_Phantom_Gaming_6;
            case var _ when name.Equals("A320M-HDV", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_HDV;
            case var _ when name.Equals("P55 Deluxe", StringComparison.OrdinalIgnoreCase):
                return Model.P55_Deluxe;
            case var _ when name.Equals("Crosshair III Formula", StringComparison.OrdinalIgnoreCase):
                return Model.CROSSHAIR_III_FORMULA;
            case var _ when name.Equals("CROSSHAIR VI HERO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_VI_HERO;
            case var _ when name.Equals("ROG CROSSHAIR VIII HERO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_VIII_HERO;
            case var _ when name.Equals("ROG CROSSHAIR VIII HERO (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_VIII_HERO_WIFI;
            case var _ when name.Equals("ROG CROSSHAIR VIII DARK HERO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_VIII_DARK_HERO;
            case var _ when name.Equals("ROG CROSSHAIR X870E HERO BTF", StringComparison.OrdinalIgnoreCase):
                    return Model.ROG_CROSSHAIR_X870E_HERO_BTF;    
            case var _ when name.Equals("ROG CROSSHAIR VIII FORMULA", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_VIII_FORMULA;
            case var _ when name.Equals("ROG CROSSHAIR VIII IMPACT", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_VIII_IMPACT;
            case var _ when name.Equals("PRIME B650-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650_PLUS;
            case var _ when name.Equals("ROG CROSSHAIR X670E EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_X670E_EXTREME;
            case var _ when name.Equals("ROG CROSSHAIR X670E HERO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_X670E_HERO;
            case var _ when name.Equals("ROG CROSSHAIR X670E GENE", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_X670E_GENE;
            case var _ when name.Equals("PROART X670E-CREATOR WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PROART_X670E_CREATOR_WIFI;
            case var _ when name.Equals("M2N-SLI DELUXE", StringComparison.OrdinalIgnoreCase):
                return Model.M2N_SLI_Deluxe;
            case var _ when name.Equals("M4A79XTD EVO", StringComparison.OrdinalIgnoreCase):
                return Model.M4A79XTD_EVO;
            case var _ when name.Equals("P5W DH Deluxe", StringComparison.OrdinalIgnoreCase):
                return Model.P5W_DH_Deluxe;
            case var _ when name.Equals("P6T", StringComparison.OrdinalIgnoreCase):
                return Model.P6T;
            case var _ when name.Equals("P6X58D-E", StringComparison.OrdinalIgnoreCase):
                return Model.P6X58D_E;
            case var _ when name.Equals("P8P67", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("P8P67 REV 3.1", StringComparison.OrdinalIgnoreCase):
                return Model.P8P67;
            case var _ when name.Equals("P8P67 EVO", StringComparison.OrdinalIgnoreCase):
                return Model.P8P67_EVO;
            case var _ when name.Equals("P8P67 PRO", StringComparison.OrdinalIgnoreCase):
                return Model.P8P67_PRO;
            case var _ when name.Equals("P8P67-M PRO", StringComparison.OrdinalIgnoreCase):
                return Model.P8P67_M_PRO;
            case var _ when name.Equals("P8Z77-V", StringComparison.OrdinalIgnoreCase):
                return Model.P8Z77_V;
            case var _ when name.Equals("P9X79", StringComparison.OrdinalIgnoreCase):
                return Model.P9X79;
            case var _ when name.Equals("Rampage Extreme", StringComparison.OrdinalIgnoreCase):
                return Model.RAMPAGE_EXTREME;
            case var _ when name.Equals("Rampage II GENE", StringComparison.OrdinalIgnoreCase):
                return Model.RAMPAGE_II_GENE;
            case var _ when name.Equals("LP BI P45-T2RS Elite", StringComparison.OrdinalIgnoreCase):
                return Model.LP_BI_P45_T2RS_Elite;
            case var _ when name.Equals("ROG STRIX B550-F GAMING (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B550_F_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX X470-I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X470_I;
            case var _ when name.Equals("ROG STRIX B450-F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B450_F_GAMING;
            case var _ when name.Equals("ROG STRIX B550-E GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B550_E_GAMING;
            case var _ when name.Equals("ROG STRIX B550-I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B550_I_GAMING;
            case var _ when name.Equals("ROG STRIX B760-I GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B760_I_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX X570-E GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X570_E_GAMING;
            case var _ when name.Equals("ROG STRIX X570-E GAMING WIFI II", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X570_E_GAMING_WIFI_II;
            case var _ when name.Equals("ROG STRIX X570-I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X570_I_GAMING;
            case var _ when name.Equals("ROG STRIX X570-F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X570_F_GAMING;
            case var _ when name.Equals("LP DK P55-T3eH9", StringComparison.OrdinalIgnoreCase):
                return Model.LP_DK_P55_T3EH9;
            case var _ when name.Equals("A890GXM-A", StringComparison.OrdinalIgnoreCase):
                return Model.A890GXM_A;
            case var _ when name.Equals("X58 SLI Classified", StringComparison.OrdinalIgnoreCase):
                return Model.X58_SLI_Classified;
            case var _ when name.Equals("132-BL-E758", StringComparison.OrdinalIgnoreCase):
                return Model.X58_3X_SLI;
            case var _ when name.Equals("965P-S3", StringComparison.OrdinalIgnoreCase):
                return Model._965P_S3;
            case var _ when name.Equals("EP45-DS3R", StringComparison.OrdinalIgnoreCase):
                return Model.EP45_DS3R;
            case var _ when name.Equals("EP45-UD3R", StringComparison.OrdinalIgnoreCase):
                return Model.EP45_UD3R;
            case var _ when name.Equals("EX58-UD5", StringComparison.OrdinalIgnoreCase):
                return Model.EX58_UD5;
            case var _ when name.Equals("EX58-EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.EX58_EXTREME;
            case var _ when name.Equals("EX58-UD3R", StringComparison.OrdinalIgnoreCase):
                return Model.EX58_UD3R;
            case var _ when name.Equals("G41M-Combo", StringComparison.OrdinalIgnoreCase):
                return Model.G41M_COMBO;
            case var _ when name.Equals("G41MT-S2", StringComparison.OrdinalIgnoreCase):
                return Model.G41MT_S2;
            case var _ when name.Equals("G41MT-S2P", StringComparison.OrdinalIgnoreCase):
                return Model.G41MT_S2P;
            case var _ when name.Equals("970A-DS3P", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("970A-DS3P FX", StringComparison.OrdinalIgnoreCase):
                return Model._970A_DS3P;
            case var _ when name.Equals("GA-970A-UD3", StringComparison.OrdinalIgnoreCase):
                return Model._970A_UD3;
            case var _ when name.Equals("GA-MA770T-UD3", StringComparison.OrdinalIgnoreCase):
                return Model.MA770T_UD3;
            case var _ when name.Equals("GA-MA770T-UD3P", StringComparison.OrdinalIgnoreCase):
                return Model.MA770T_UD3P;
            case var _ when name.Equals("GA-MA785GM-US2H", StringComparison.OrdinalIgnoreCase):
                return Model.MA785GM_US2H;
            case var _ when name.Equals("GA-MA785GMT-UD2H", StringComparison.OrdinalIgnoreCase):
                return Model.MA785GMT_UD2H;
            case var _ when name.Equals("GA-MA78LM-S2H", StringComparison.OrdinalIgnoreCase):
                return Model.MA78LM_S2H;
            case var _ when name.Equals("GA-MA790X-UD3P", StringComparison.OrdinalIgnoreCase):
                return Model.MA790X_UD3P;
            case var _ when name.Equals("GA-MA790X-DS4", StringComparison.OrdinalIgnoreCase):
                return Model.MA790X_DS4;
            case var _ when name.Equals("H55-USB3", StringComparison.OrdinalIgnoreCase):
                return Model.H55_USB3;
            case var _ when name.Equals("H55N-USB3", StringComparison.OrdinalIgnoreCase):
                return Model.H55N_USB3;
            case var _ when name.Equals("H61M-DGS", StringComparison.OrdinalIgnoreCase):
                return Model.H61M_DGS;
            case var _ when name.Equals("H61M-DS2 REV 1.2", StringComparison.OrdinalIgnoreCase):
                return Model.H61M_DS2_REV_1_2;
            case var _ when name.Equals("H61M-USB3-B3 REV 2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H61M_USB3_B3_REV_2_0;
            case var _ when name.Equals("H67A-UD3H-B3", StringComparison.OrdinalIgnoreCase):
                return Model.H67A_UD3H_B3;
            case var _ when name.Equals("H67A-USB3-B3", StringComparison.OrdinalIgnoreCase):
                return Model.H67A_USB3_B3;
            case var _ when name.Equals("H97-D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H97_D3H;
            case var _ when name.Equals("H81M-HD3", StringComparison.OrdinalIgnoreCase):
                return Model.H81M_HD3;
            case var _ when name.Equals("B75M-D3H", StringComparison.OrdinalIgnoreCase):
                return Model.B75M_D3H;
            case var _ when name.Equals("P35-DS3", StringComparison.OrdinalIgnoreCase):
                return Model.P35_DS3;
            case var _ when name.Equals("P35-DS3L", StringComparison.OrdinalIgnoreCase):
                return Model.P35_DS3L;
            case var _ when name.Equals("P55-UD4", StringComparison.OrdinalIgnoreCase):
                return Model.P55_UD4;
            case var _ when name.Equals("P55A-UD3", StringComparison.OrdinalIgnoreCase):
                return Model.P55A_UD3;
            case var _ when name.Equals("P55M-UD4", StringComparison.OrdinalIgnoreCase):
                return Model.P55M_UD4;
            case var _ when name.Equals("P67A-UD3-B3", StringComparison.OrdinalIgnoreCase):
                return Model.P67A_UD3_B3;
            case var _ when name.Equals("P67A-UD3R-B3", StringComparison.OrdinalIgnoreCase):
                return Model.P67A_UD3R_B3;
            case var _ when name.Equals("P67A-UD4-B3", StringComparison.OrdinalIgnoreCase):
                return Model.P67A_UD4_B3;
            case var _ when name.Equals("P8Z68-V PRO", StringComparison.OrdinalIgnoreCase):
                return Model.P8Z68_V_PRO;
            case var _ when name.Equals("X38-DS5", StringComparison.OrdinalIgnoreCase):
                return Model.X38_DS5;
            case var _ when name.Equals("X58A-UD3R", StringComparison.OrdinalIgnoreCase):
                return Model.X58A_UD3R;
            case var _ when name.Equals("Z270 PC MATE", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("Z270 PC MATE (MS-7A72)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_PC_MATE;
            case var _ when name.Equals("Z77 MPower", StringComparison.OrdinalIgnoreCase):       // MS-7751 Rev 4.x
            case var _ when name.Equals("Z77 MPower (MS-7751)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("Z77A-GD65", StringComparison.OrdinalIgnoreCase):        // MS-7751 Rev >1.x
            case var _ when name.Equals("Z77A-GD65 (MS-7751)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("Z77A-GD65 GAMING", StringComparison.OrdinalIgnoreCase): // MS-7751 Rev 2.x
            case var _ when name.Equals("Z77A-GD65 GAMING (MS-7751)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("Z77A-GD55", StringComparison.OrdinalIgnoreCase):        // MS-7751 Rev 1.x
            case var _ when name.Equals("Z77A-GD55 (MS-7751)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("Z77A-GD80", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("Z77A-GD80 (MS-7757)", StringComparison.OrdinalIgnoreCase):
                return Model.Z77_MS7751;
            case var _ when name.Equals("Z68A-GD80", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("Z68A-GD80 (MS-7672)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("P67A-GD80", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("P67A-GD80 (MS-7672)", StringComparison.OrdinalIgnoreCase):
                return Model.Z68_MS7672;
            case var _ when name.Equals("X79-UD3", StringComparison.OrdinalIgnoreCase):
                return Model.X79_UD3;
            case var _ when name.Equals("Z68A-D3H-B3", StringComparison.OrdinalIgnoreCase):
                return Model.Z68A_D3H_B3;
            case var _ when name.Equals("Z68AP-D3", StringComparison.OrdinalIgnoreCase):
                return Model.Z68AP_D3;
            case var _ when name.Equals("Z68X-UD3H-B3", StringComparison.OrdinalIgnoreCase):
                return Model.Z68X_UD3H_B3;
            case var _ when name.Equals("Z68X-UD7-B3", StringComparison.OrdinalIgnoreCase):
                return Model.Z68X_UD7_B3;
            case var _ when name.Equals("Z68XP-UD3R", StringComparison.OrdinalIgnoreCase):
                return Model.Z68XP_UD3R;
            case var _ when name.Equals("Z170N-WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170N_WIFI;
            case var _ when name.Equals("Z390 M GAMING-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_M_GAMING;
            case var _ when name.Equals("Z390 AORUS ULTRA", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("Z390 AORUS ULTRA-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_AORUS_ULTRA;
            case var _ when name.Equals("Z390 AORUS PRO-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_AORUS_PRO;
            case var _ when name.Equals("Z390 UD", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_UD;
            case var _ when name.Equals("Z690 AORUS PRO", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AORUS_PRO;
            case var _ when name.Equals("Z690 AORUS ULTRA", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AORUS_ULTRA;
            case var _ when name.Equals("Z690 AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AORUS_MASTER;
            case var _ when name.Equals("Z690 GAMING X DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_GAMING_X_DDR4;
            case var _ when name.Equals("Z790 AORUS PRO X", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("Z790 AORUS PRO X WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_PRO_X;
            case var _ when name.Equals("Z790 UD", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_UD;
            case var _ when name.Equals("Z790 UD AC", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_UD_AC;
            case var _ when name.Equals("Z790 GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_GAMING_X;
            case var _ when name.Equals("Z790 GAMING X AX", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_GAMING_X_AX;
            case var _ when name.Equals("FH67", StringComparison.OrdinalIgnoreCase):
                return Model.FH67;
            case var _ when name.Equals("AX370-Gaming K7", StringComparison.OrdinalIgnoreCase):
                return Model.AX370_Gaming_K7;
            case var _ when name.Equals("PRIME X370-PRO", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X370_PRO;
            case var _ when name.Equals("PRIME X470-PRO", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X470_PRO;
            case var _ when name.Equals("PRIME X570-PRO", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X570_PRO;
            case var _ when name.Equals("ProArt X570-CREATOR WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PROART_X570_CREATOR_WIFI;
            case var _ when name.Equals("Pro WS X570-ACE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_X570_ACE;
            case var _ when name.Equals("ROG MAXIMUS X APEX", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_X_APEX;
            case var _ when name.Equals("AB350-Gaming 3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AB350_Gaming_3;
            case var _ when name.Equals("X399 AORUS Gaming 7", StringComparison.OrdinalIgnoreCase):
                return Model.X399_AORUS_Gaming_7;
            case var _ when name.Equals("ROG ZENITH EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_ZENITH_EXTREME;
            case var _ when name.Equals("ROG ZENITH II EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_ZENITH_II_EXTREME;
            case var _ when name.Equals("Z170-A", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_A;
            case var _ when name.Equals("Z170 PRO GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_PRO_GAMING;
            case var _ when name.Equals("B150M-C", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_C;
            case var _ when name.Equals("B150M-C D3", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_C_D3;
            case var _ when name.Equals("Z77 Pro4-M", StringComparison.OrdinalIgnoreCase):
                return Model.Z77Pro4M;
            case var _ when name.Equals("X570 Pro4", StringComparison.OrdinalIgnoreCase):
                return Model.X570_Pro4;
            case var _ when name.Equals("X570 Taichi", StringComparison.OrdinalIgnoreCase):
                return Model.X570_Taichi;
            case var _ when name.Equals("X570 Phantom Gaming-ITX/TB3", StringComparison.OrdinalIgnoreCase):
                return Model.X570_Phantom_Gaming_ITX;
            case var _ when name.Equals("X570 Phantom Gaming 4", StringComparison.OrdinalIgnoreCase):
                return Model.X570_Phantom_Gaming_4;
            case var _ when name.Equals("AX370-Gaming 5", StringComparison.OrdinalIgnoreCase):
                return Model.AX370_Gaming_5;
            case var _ when name.Equals("TUF X470-PLUS GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_X470_PLUS_GAMING;
            case var _ when name.Equals("TUF GAMING X870-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_X870_PLUS_WIFI;
            case var _ when name.Equals("B360M PRO-VDH (MS-7B24)", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_PRO_VDH;
            case var _ when name.Equals("A320M-S2H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_S2H_CF;
            case var _ when name.Equals("B360M H", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_H;
            case var _ when name.Equals("B550-A PRO (MS-7C56)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("PRO B550-VC (MS-7C56)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("MPG B550 GAMING PLUS (MS-7C56)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B550-A PRO[CEC] (MS-7C56)", StringComparison.OrdinalIgnoreCase):
                return Model.B550A_PRO;
            case var _ when name.Equals("B450-A PRO (MS-7B86)", StringComparison.OrdinalIgnoreCase):
                return Model.B450A_PRO;
            case var _ when name.Equals("B350 GAMING PLUS (MS-7A34)", StringComparison.OrdinalIgnoreCase):
                return Model.B350_Gaming_Plus;
            case var _ when name.Equals("B450 AORUS PRO", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450 AORUS PRO WIFI", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450 AORUS PRO-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B450_AORUS_PRO;
            case var _ when name.Equals("B450 GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.B450_GAMING_X;
            case var _ when name.Equals("B450 AORUS ELITE", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450 AORUS ELITE V2", StringComparison.OrdinalIgnoreCase):
                return Model.B450_AORUS_ELITE;
            case var _ when name.Equals("B450M AORUS ELITE", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450M AORUS ELITE-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_AORUS_ELITE;
            case var _ when name.Equals("B450M GAMING", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450M GAMING-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_GAMING;
            case var _ when name.Equals("B450M AORUS M", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450M AORUS M-CF", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450 AORUS M", StringComparison.OrdinalIgnoreCase):
                return Model.B450_AORUS_M;
            case var _ when name.Equals("B450M DS3H", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450M DS3H WIFI", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450M DS3H-CF", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450M DS3H WIFI-CF", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450M DS3H V2", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450M DS3H V2-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_DS3H;
            case var _ when name.Equals("B450M S2H", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450M S2H V2", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450M S2H-CF", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450M S2H V2-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_S2H;
            case var _ when name.Equals("B450M H", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450M H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_H;
            case var _ when name.Equals("B450M K", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450M K-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_K;
            case var _ when name.Equals("B450M I AORUS PRO WIFI", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450M I AORUS PRO WIFI-CF", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B450 I AORUS PRO WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B450_I_AORUS_PRO_WIFI;
            case var _ when name.Equals("X470 AORUS GAMING 7 WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X470_AORUS_GAMING_7_WIFI;
            case var _ when name.Equals("X570 AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.X570_AORUS_MASTER;
            case var _ when name.Equals("X570 AORUS PRO", StringComparison.OrdinalIgnoreCase):
                return Model.X570_AORUS_PRO;
            case var _ when name.Equals("X570 AORUS ULTRA", StringComparison.OrdinalIgnoreCase):
                return Model.X570_AORUS_ULTRA;
            case var _ when name.Equals("X570 GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.X570_GAMING_X;
            case var _ when name.Equals("TUF GAMING X570-PLUS (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_X570_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B550M-PLUS (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B550M_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B760M-PLUS WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B760M_PLUS_WIFI_D4;
            case var _ when name.Equals("B360 AORUS GAMING 3 WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B360_AORUS_GAMING_3_WIFI_CF;
            case var _ when name.Equals("B550I AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.B550I_AORUS_PRO_AX;
            case var _ when name.Equals("B550M AORUS PRO", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B550M AORUS PRO-P", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_AORUS_PRO;
            case var _ when name.Equals("B550M AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_AORUS_PRO_AX;
            case var _ when name.Equals("B550M AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_AORUS_ELITE;
            case var _ when name.Equals("B550M GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_GAMING;
            case var _ when name.Equals("B550M DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_DS3H;
            case var _ when name.Equals("B550M DS3H AC", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_DS3H_AC;
            case var _ when name.Equals("B550M S2H", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_S2H;
            case var _ when name.Equals("B550M H", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_H;
            case var _ when name.Equals("B550 AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.B550_AORUS_MASTER;
            case var _ when name.Equals("B550 AORUS PRO", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B550 AORUS PRO V2", StringComparison.OrdinalIgnoreCase):
                return Model.B550_AORUS_PRO;
            case var _ when name.Equals("B550 AORUS PRO AC", StringComparison.OrdinalIgnoreCase):
                return Model.B550_AORUS_PRO_AC;
            case var _ when name.Equals("B550 AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.B550_AORUS_PRO_AX;
            case var _ when name.Equals("B550 VISION D", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B550 VISION D-P", StringComparison.OrdinalIgnoreCase):
                return Model.B550_VISION_D;
            case var _ when name.Equals("B550 AORUS ELITE", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B550 AORUS ELITE V2", StringComparison.OrdinalIgnoreCase):
                return Model.B550_AORUS_ELITE;
            case var _ when name.Equals("B550 AORUS ELITE AX", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B550 AORUS ELITE AX V2", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B550 AORUS ELITE AX V3", StringComparison.OrdinalIgnoreCase):
                return Model.B550_AORUS_ELITE_AX;
            case var _ when name.Equals("B550 GAMING X", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B550 GAMING X V2", StringComparison.OrdinalIgnoreCase):
                return Model.B550_GAMING_X;
            case var _ when name.Equals("B550 UD AC", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B550 UD AC-Y1", StringComparison.OrdinalIgnoreCase):
                return Model.B550_UD_AC;
            case var _ when name.Equals("B560M AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_AORUS_ELITE;
            case var _ when name.Equals("B560M AORUS PRO", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_AORUS_PRO;
            case var _ when name.Equals("B560M AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_AORUS_PRO_AX;
            case var _ when name.Equals("B560I AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.B560I_AORUS_PRO_AX;
            case var _ when name.Equals("B650 AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.B650_AORUS_ELITE;
            case var _ when name.Equals("B650 EAGLE AX", StringComparison.OrdinalIgnoreCase):
                return Model.B650_EAGLE_AX;
            case var _ when name.Equals("B650 AORUS ELITE AX", StringComparison.OrdinalIgnoreCase):
                return Model.B650_AORUS_ELITE_AX;
            case var _ when name.Equals("B650 AORUS ELITE V2", StringComparison.OrdinalIgnoreCase):
                return Model.B650_AORUS_ELITE_V2;
            case var _ when name.Equals("B650 AORUS ELITE AX V2", StringComparison.OrdinalIgnoreCase):
                return Model.B650_AORUS_ELITE_AX_V2;
            case var _ when name.Equals("B650 AORUS ELITE AX ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B650_AORUS_ELITE_AX_ICE;
            case var _ when name.Equals("B650 GAMING X AX", StringComparison.OrdinalIgnoreCase):
                return Model.B650_GAMING_X_AX;
            case var _ when name.Equals("B650E AORUS ELITE AX ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B650E_AORUS_ELITE_AX_ICE;
            case var _ when name.Equals("B650M AORUS PRO", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_AORUS_PRO;
            case var _ when name.Equals("B650M AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_AORUS_PRO_AX;
            case var _ when name.Equals("B650M AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_AORUS_ELITE;
            case var _ when name.Equals("B650M AORUS ELITE AX", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_AORUS_ELITE_AX;
            case var _ when name.Equals("B650I AX", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("A620I AX", StringComparison.OrdinalIgnoreCase):
                return Model.B650I_AX;
            case var _ when name.Equals("ROG STRIX Z370-G GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z370_G_GAMING;
            case var _ when name.Equals("ROG STRIX Z390-E GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z390_E_GAMING;
            case var _ when name.Equals("ROG STRIX Z390-F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z390_F_GAMING;
            case var _ when name.Equals("ROG STRIX Z390-I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z390_I_GAMING;
            case var _ when name.Equals("ROG STRIX Z690-A GAMING WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z690_A_GAMING_WIFI_D4;
            case var _ when name.Equals("ROG STRIX Z690-G GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z690_G_GAMING_WIFI;
            case var _ when name.Equals("ROG MAXIMUS XI FORMULA", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XI_FORMULA;
            case var _ when name.Equals("ROG MAXIMUS XI HERO", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("ROG MAXIMUS XI HERO (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XI_HERO;
            case var _ when name.Equals("ROG MAXIMUS XII FORMULA", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XII_Z490_FORMULA;
            case var _ when name.Equals("ROG MAXIMUS X HERO (WI-FI AC)", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_X_HERO_WIFI_AC;
            case var _ when name.Equals("ROG MAXIMUS Z690 FORMULA", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z690_FORMULA;
            case var _ when name.Equals("ROG MAXIMUS Z690 HERO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z690_HERO;
            case var _ when name.Equals("ROG MAXIMUS Z690 EXTREME GLACIAL", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z690_EXTREME_GLACIAL;
            case var _ when name.Equals("ROG STRIX X670E-A GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X670E_A_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX X670E-E GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X670E_E_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX X670E-F GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X670E_F_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B850-A GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B850_A_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B850-E GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B850_E_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B850-I GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B850_I_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX X870E-E GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X870E_E_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX X870E-E GAMING WIFI7 R2", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X870E_E_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX X870E-H GAMING WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X870E_H_GAMING_WIFI7;
            case var _ when name.Equals("ROG STRIX X870-F GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X870_F_GAMING_WIFI;
            case var _ when name.Equals("B660GTN", StringComparison.OrdinalIgnoreCase):
                return Model.B660GTN;
            case var _ when name.Equals("X670E VALKYRIE", StringComparison.OrdinalIgnoreCase):
                return Model.X670E_Valkyrie;
            case var _ when name.Equals("ROG MAXIMUS Z790 HERO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z790_HERO;
            case var _ when name.Equals("ROG MAXIMUS Z790 DARK HERO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z790_DARK_HERO;
            case var _ when name.Equals("PRIME Z690-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z690_A;
            case var _ when name.Equals("Z690 Steel Legend WiFi 6E", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("Z690 Steel Legend", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_Steel_Legend;
            case var _ when name.Equals("Z690 Extreme WiFi 6E", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("Z690 Extreme", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_Extreme;
            case var _ when name.Equals("Z790 Pro RS", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("Z790 Pro RS WiFi", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_Pro_RS;
            case var _ when name.Equals("Z790 Taichi", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("Z790 Taichi Carrara", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_Taichi;
            case var _ when name.Equals("B650M-C", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B650M-CW", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B650M-CX", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B650M-CWX", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_C;
            case var _ when name.Equals("B650M GAMING PLUS WIFI (MS-7E24)", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_Gaming_Plus_Wifi;
            case var _ when name.Equals("MAG B650 TOMAHAWK WIFI (MS-7D75)", StringComparison.OrdinalIgnoreCase):
                return Model.B650_TOMAHAWK_WIFI;
            case var _ when name.Equals("B660 DS3H DDR4-Y1", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B660 DS3H DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660_DS3H_DDR4;
            case var _ when name.Equals("B660 DS3H AC DDR4-Y1", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B660 DS3H AC DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660_DS3H_AC_DDR4;
            case var _ when name.Equals("B660M DS3H AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_DS3H_AX_DDR4;
            case var _ when name.Equals("MEG X570 UNIFY", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("MEG X570 UNIFY (MS-7C35)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("MEG X570 ACE", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("MEG X570 ACE (MS-7C35)", StringComparison.OrdinalIgnoreCase):
                return Model.X570_MS7C35;
            case var _ when name.Equals("ROG STRIX Z790-I GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z790_I_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z790-E GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z790_E_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z790-E GAMING WIFI II", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z790_E_GAMING_WIFI_II;
            case var _ when name.Equals("ROG STRIX Z890-E GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z890_E_GAMING_WIFI;
            case var _ when name.Equals("MPG X570 GAMING PLUS (MS-7C37)", StringComparison.OrdinalIgnoreCase):
                return Model.X570_Gaming_Plus;
            case var _ when name.Equals("ROG MAXIMUS Z790 FORMULA", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z790_FORMULA;
            case var _ when name.Equals("Z790 Nova WiFi", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_Nova_WiFi;
            case var _ when name.Equals("ROG MAXIMUS XII HERO (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XII_HERO_WIFI;
            case var _ when name.Equals("X670E AORUS XTREME", StringComparison.OrdinalIgnoreCase):
                return Model.X670E_AORUS_XTREME;
            case var _ when name.Equals("X870E AORUS PRO", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AORUS_PRO;
            case var _ when name.Equals("X870E AORUS PRO ICE", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AORUS_PRO_ICE;
            case var _ when name.Equals("ROG STRIX X870-I GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X870_I_GAMING_WIFI;
            case var _ when name.Equals("X870E AORUS XTREME AI TOP", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AORUS_XTREME_AI_TOP;
            case var _ when name.Equals("PROART X870E-CREATOR WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PROART_X870E_CREATOR_WIFI;
            case var _ when name.Equals("PRIME X870-P", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X870_P;
            case var _ when name.Equals("ROG STRIX X870-I GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X870_I_GAMING_WIFI;
            case var _ when name.Equals("ROG CROSSHAIR X870E APEX", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_X870E_APEX;
            case var _ when name.Equals("ROG CROSSHAIR X870E HERO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_X870E_HERO;
            case var _ when name.Equals("ROG CROSSHAIR X870E DARK HERO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_X870E_DARK_HERO;
            case var _ when name.Equals("ROG CROSSHAIR X870E GLACIAL", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_X870E_GLACIAL;
            case var _ when name.Equals("MPG Z890 CARBON WIFI (MS-7E17)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_CARBON_WIFI;
            case var _ when name.Equals("MAG X870E TOMAHAWK WIFI (MS-7E59)", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_TOMAHAWK_WIFI;
            case var _ when name.Equals("MPG X870E CARBON WIFI (MS-7E49)", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_CARBON_WIFI;
            case var _ when name.Equals("MPG Z890 EDGE TI WIFI (MS-7E19)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_EDGE_TI_WIFI;
            case var _ when name.Equals("X11SWN-E", StringComparison.OrdinalIgnoreCase):
                return Model.X11SWN_E;
            case var _ when name.Equals("PRO B840-P WIFI (MS-7E57)", StringComparison.OrdinalIgnoreCase):
                return Model.B840P_PRO_WIFI;
            case var _ when name.Equals("B840M GAMING PLUS WIFI6E (MS-7E77)", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_GAMING_PLUS_WIFI6E;
            case var _ when name.Equals("B850 GAMING PLUS WIFI6E (MS-7E80)", StringComparison.OrdinalIgnoreCase):
                return Model.B850_GAMING_PLUS_WIFI6E;
            case var _ when name.Equals("PRO B850-P WIFI (MS-7E56)", StringComparison.OrdinalIgnoreCase):
                return Model.B850P_PRO_WIFI;
            case var _ when name.Equals("PRO B850-S WIFI6E (MS-7E80)", StringComparison.OrdinalIgnoreCase):
                return Model.B850S_PRO_WIFI6E;
            case var _ when name.Equals("PRO B850M-A WIFI (MS-7E66)", StringComparison.OrdinalIgnoreCase):
                return Model.B850MA_PRO_WIFI;
            case var _ when name.Equals("PRO B850M-A WIFI PZ (MS-7E78)", StringComparison.OrdinalIgnoreCase):
                return Model.B850MA_PRO_WIFI_PZ;
            case var _ when name.Equals("PRO B850M-P WIFI (MS-7E71)", StringComparison.OrdinalIgnoreCase):
                return Model.B850MP_PRO_WIFI;
            case var _ when name.Equals("B850 GAMING PLUS WIFI (MS-7E56)", StringComparison.OrdinalIgnoreCase):
                return Model.B850_GAMING_PLUS_WIFI;
            case var _ when name.Equals("B850 GAMING PLUS WIFI PZ (MS-7E75)", StringComparison.OrdinalIgnoreCase):
                return Model.B850_GAMING_PLUS_WIFI_PZ;
            case var _ when name.Equals("B850M GAMING PLUS WIFI (MS-7E66)", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_GAMING_PLUS_WIFI;
            case var _ when name.Equals("B850M GAMING PLUS WIFI6E (MS-7E81)", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_GAMING_PLUS_WIFI6E;
            case var _ when name.Equals("MAG B850M MORTAR (MS-7E61)", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_MORTAR;
            case var _ when name.Equals("MAG B850M MORTAR WIFI (MS-7E61)", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_MORTAR_WIFI;
            case var _ when name.Equals("MAG B850 TOMAHAWK WIFI (MS-7E53)", StringComparison.OrdinalIgnoreCase):
                return Model.B850_TOMAHAWK_WIFI;
            case var _ when name.Equals("MAG B850 TOMAHAWK MAX WIFI (MS-7E62)", StringComparison.OrdinalIgnoreCase):
                return Model.B850_TOMAHAWK_MAX_WIFI;
            case var _ when name.Equals("MPG B850 EDGE TI WIFI (MS-7E62)", StringComparison.OrdinalIgnoreCase):
                return Model.B850_EDGE_TI_WIFI;
            case var _ when name.Equals("MPG B850I EDGE TI WIFI (MS-7E79)", StringComparison.OrdinalIgnoreCase):
                return Model.B850I_EDGE_TI_WIFI;
            case var _ when name.Equals("B850MPOWER (MS-7E83)", StringComparison.OrdinalIgnoreCase):
                return Model.B850MPOWER;
            case var _ when name.Equals("X870 GAMING PLUS WIFI (MS-7E47)", StringComparison.OrdinalIgnoreCase):
                return Model.X870_GAMING_PLUS_WIFI;
            case var _ when name.Equals("X870E GAMING PLUS WIFI (MS-7E70)", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_GAMING_PLUS_WIFI;
            case var _ when name.Equals("MAG X870 TOMAHAWK WIFI (MS-7E51)", StringComparison.OrdinalIgnoreCase):
                return Model.X870_TOMAHAWK_WIFI;
            case var _ when name.Equals("MAG X870E TOMAHAWK WIFI (MS-7E59)", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_TOMAHAWK_WIFI;
            case var _ when name.Equals("MAG X870E TOMAHAWK MAX WIFI PZ (MS-7E84)", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_TOMAHAWK_MAX_WIFI_PZ;
            case var _ when name.Equals("MEG X870E GODLIKE (MS-7E48)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("MEG X870E GODLIKE X EDITION (MS-7E48)", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_GODLIKE;
            case var _ when name.Equals("PRO X870-P WIFI (MS-7E47)", StringComparison.OrdinalIgnoreCase):
                return Model.X870P_PRO_WIFI;
            case var _ when name.Equals("PRO X870E-P WIFI (MS-7E70)", StringComparison.OrdinalIgnoreCase):
                return Model.X870EP_PRO_WIFI;
            case var _ when name.Equals("MPG X870E CARBON WIFI (MS-7E49)", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_CARBON_WIFI;
            case var _ when name.Equals("MPG X870E EDGE TI WIFI (MS-7E59)", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_EDGE_TI_WIFI;
            case var _ when name.Equals("MEG X870E ACE MAX (MS-7E85)", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_ACE_MAX;
            case var _ when name.Equals("MEG X870E UNIFY-X MAX (MS-7E73)", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_UNIFY_X_MAX;
            case var _ when name.Equals("MEG Z790 GODLIKE MAX (MS-7D85)", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_GODLIKE_MAX;
            case var _ when name.Equals("MEG Z890 ACE (MS-7E22)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_ACE;
            case var _ when name.Equals("MEG Z890 UNIFY-X (MS-7E20)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_UNIFY_X;
            case var _ when name.Equals("MAG Z890 TOMAHAWK WIFI (MS-7E32)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_TOMAHAWK_WIFI;
            case var _ when name.Equals("MPG Z890 CARBON WIFI (MS-7E17)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_CARBON_WIFI;
            case var _ when name.Equals("MPG Z890 EDGE TI WIFI (MS-7E19)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_EDGE_TI_WIFI;
            case var _ when name.Equals("MPG Z890I EDGE TI WIFI (MS-7E33)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890I_EDGE_TI_WIFI;
            case var _ when name.Equals("PRO Z890-P WIFI (MS-7E34)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890P_PRO_WIFI;
            case var _ when name.Equals("PRO Z890-A WIFI (MS-7E32)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890A_PRO_WIFI;
            case var _ when name.Equals("PRO Z890-S WIFI (MS-7E54)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890S_PRO_WIFI;
            case var _ when name.Equals("Z890 GAMING PLUS WIFI (MS-7E34)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_GAMING_PLUS_WIFI;
            case var _ when name.Equals("PRO Z890-S WIFI PZ (MS-7E58)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890S_PRO_WIFI_PROJECT_ZERO;
            case var _ when name.Equals("B460M-A PRO (MS-7C88)", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_A_PRO;
            case var _ when name.Equals("B460M BOMBER (MS-7C88)", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_BOMBER;
            case var _ when name.Equals("B460M PRO (MS-7C88)", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_PRO;
            case var _ when name.Equals("B460M PRO-VDH (MS-7C83)", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_PRO_VDH;
            case var _ when name.Equals("B460M PRO-VDH WIFI (MS-7C83)", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_PRO_VDH_WIFI;
            case var _ when name.Equals("B460M-X (MS-7C88)", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_X;
            case var _ when name.Equals("B560M-A PRO (MS-7D20)", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_A_PRO;
            case var _ when name.Equals("B560M BOMBER (MS-7D20)", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_BOMBER;
            case var _ when name.Equals("B560M PLUS (MS-7D22)", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_PLUS;
            case var _ when name.Equals("B560M PRO (MS-7D20)", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_PRO;
            case var _ when name.Equals("B560M PRO-E (MS-7D22)", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_PRO_E;
            case var _ when name.Equals("B560M PRO-VDH (MS-7D18)", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_PRO_VDH;
            case var _ when name.Equals("B560M PRO-VDH WIFI (MS-7D18)", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_PRO_VDH_WIFI;
            case var _ when name.Equals("B560-A PRO (MS-7D15)", StringComparison.OrdinalIgnoreCase):
                return Model.B560_A_PRO;
            case var _ when name.Equals("H410I PRO WIFI (MS-7C86)", StringComparison.OrdinalIgnoreCase):
                return Model.H410I_PRO_WIFI;
            case var _ when name.Equals("H410M-A PRO (MS-7C89)", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_A_PRO;
            case var _ when name.Equals("H410M BOMBER (MS-7C89)", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_BOMBER;
            case var _ when name.Equals("H410M PRO (MS-7C89)", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_PRO;
            case var _ when name.Equals("H410M PRO-C (MS-7D01)", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_PRO_C;
            case var _ when name.Equals("H410M PRO-VH (MS-7C89)", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_PRO_VH;
            case var _ when name.Equals("H510I PRO WIFI (MS-7D16)", StringComparison.OrdinalIgnoreCase):
                return Model.H510I_PRO_WIFI;
            case var _ when name.Equals("H510M-A PRO (MS-7D22)", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_A_PRO;
            case var _ when name.Equals("H510M BOMBER (MS-7D22)", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_BOMBER;
            case var _ when name.Equals("H510M PLUS (MS-7D82)", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_PLUS;
            case var _ when name.Equals("H510M PRO (MS-7D22)", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_PRO;
            case var _ when name.Equals("H510M PRO-E (MS-7D23)", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_PRO_E;
            case var _ when name.Equals("H510M PRO WIFI 6 (MS-7D22)", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_PRO_WIFI_6;
            case var _ when name.Equals("H510TI-S01 (MS-7D35)", StringComparison.OrdinalIgnoreCase):
                return Model.H510TI_S01;
            case var _ when name.Equals("H510TI-S03 (MS-7D35)", StringComparison.OrdinalIgnoreCase):
                return Model.H510TI_S03;
            case var _ when name.Equals("H510TI-S05 (MS-7D35)", StringComparison.OrdinalIgnoreCase):
                return Model.H510TI_S05;
            case var _ when name.Equals("H510TI-S09 (MS-7D35)", StringComparison.OrdinalIgnoreCase):
                return Model.H510TI_S09;
            case var _ when name.Equals("MAG B460M BAZOOKA (MS-7C83)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B460M_BAZOOKA;
            case var _ when name.Equals("MAG B460M MORTAR (MS-7C82)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B460M_MORTAR;
            case var _ when name.Equals("MAG B460M MORTAR WIFI (MS-7C82)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B460M_MORTAR_WIFI;
            case var _ when name.Equals("MAG B460 TOMAHAWK (MS-7C81)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B460_TOMAHAWK;
            case var _ when name.Equals("MAG B460 TORPEDO (MS-7C81)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B460_TORPEDO;
            case var _ when name.Equals("MAG B560M BAZOOKA (MS-7D18)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B560M_BAZOOKA;
            case var _ when name.Equals("MAG B560M MORTAR (MS-7D17)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B560M_MORTAR;
            case var _ when name.Equals("MAG B560M MORTAR WIFI (MS-7D17)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B560M_MORTAR_WIFI;
            case var _ when name.Equals("MAG B560 TOMAHAWK WIFI (MS-7D15)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B560_TOMAHAWK_WIFI;
            case var _ when name.Equals("MAG B560 TORPEDO (MS-7D15)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B560_TORPEDO;
            case var _ when name.Equals("MAG Z490 TOMAHAWK (MS-7C80)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_Z490_TOMAHAWK;
            case var _ when name.Equals("MAG Z590 TOMAHAWK WIFI (MS-7D08)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_Z590_TOMAHAWK_WIFI;
            case var _ when name.Equals("MAG Z590 TORPEDO (MS-7D08)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_Z590_TORPEDO;
            case var _ when name.Equals("MEG Z490I UNIFY (MS-7C77)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_Z490I_UNIFY;
            case var _ when name.Equals("MEG Z490 UNIFY (MS-7C71)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_Z490_UNIFY;
            case var _ when name.Equals("MEG Z590 ACE (MS-7D04)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_Z590_ACE;
            case var _ when name.Equals("MEG Z590 ACE GOLD EDITION (MS-7D04)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_Z590_ACE_GOLD_EDITION;
            case var _ when name.Equals("MEG Z590 UNIFY (MS-7D38)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_Z590_UNIFY;
            case var _ when name.Equals("MPG B460I GAMING EDGE WIFI (MS-7C86)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_B460I_GAMING_EDGE_WIFI;
            case var _ when name.Equals("MPG B560I GAMING EDGE (MS-7D19)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_B560I_GAMING_EDGE;
            case var _ when name.Equals("MPG B560I GAMING EDGE WIFI (MS-7D19)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_B560I_GAMING_EDGE_WIFI;
            case var _ when name.Equals("MPG Z490M GAMING EDGE WIFI (MS-7C76)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z490M_GAMING_EDGE_WIFI;
            case var _ when name.Equals("MPG Z490 GAMING CARBON WIFI (MS-7C73)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z490_GAMING_CARBON_WIFI;
            case var _ when name.Equals("MPG Z490 GAMING EDGE WIFI (MS-7C79)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z490_GAMING_EDGE_WIFI;
            case var _ when name.Equals("MPG Z490 GAMING PLUS (MS-7C75)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z490_GAMING_PLUS;
            case var _ when name.Equals("MPG Z590 CARBON EK X (MS-7D06)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z590_CARBON_EK_X;
            case var _ when name.Equals("MPG Z590 GAMING CARBON WIFI (MS-7D06)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z590_GAMING_CARBON_WIFI;
            case var _ when name.Equals("MPG Z590 GAMING EDGE WIFI (MS-7D07)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z590_GAMING_EDGE_WIFI;
            case var _ when name.Equals("MPG Z590 GAMING FORCE (MS-7D06)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z590_GAMING_FORCE;
            case var _ when name.Equals("MPG Z590 GAMING PLUS (MS-7D07)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z590_GAMING_PLUS;
            case var _ when name.Equals("PRO H410M-B (MS-7D82)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H410M_B;
            case var _ when name.Equals("Z490-A PRO (MS-7C75)", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_A_PRO;
            case var _ when name.Equals("Z590-A PRO (MS-7D09)", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_A_PRO;
            case var _ when name.Equals("Z590 PLUS (MS-7D11)", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_PLUS;
            case var _ when name.Equals("Z590 PRO WIFI (MS-7D09)", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_PRO_WIFI;
            case var _ when name.Equals("Z590-S01 (MS-7D11)", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_S01;
            case var _ when name.Equals("B660M BOMBER DDR4 (MS-7D46)", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_BOMBER_DDR4;
            case var _ when name.Equals("B660M PLUS DDR4 (MS-7D46)", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_PLUS_DDR4;
            case var _ when name.Equals("B760M BOMBER (MS-7D90)", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_BOMBER;
            case var _ when name.Equals("B760M BOMBER DDR4 (MS-7D90)", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_BOMBER_DDR4;
            case var _ when name.Equals("B760M BOMBER WIFI (MS-7D90)", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_BOMBER_WIFI;
            case var _ when name.Equals("B760M GAMING PLUS WIFI (MS-7D99)", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_PLUS_WIFI;
            case var _ when name.Equals("B760M GAMING PLUS WIFI DDR4 II (MS-7D99)", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_PLUS_WIFI_DDR4_II;
            case var _ when name.Equals("B760M-X (MS-7D90)", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_X;
            case var _ when name.Equals("B760 GAMING PLUS WIFI (MS-7D98)", StringComparison.OrdinalIgnoreCase):
                return Model.B760_GAMING_PLUS_WIFI;
            case var _ when name.Equals("H610M BOMBER DDR4 (MS-7D46)", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_BOMBER_DDR4;
            case var _ when name.Equals("MAG B660M BAZOOKA DDR4 (MS-7D43)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("MAG B660M BAZOOKA DDR4(MS-7D43)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B660M_BAZOOKA_DDR4;
            case var _ when name.Equals("MAG B660M MORTAR (MS-7D42)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B660M_MORTAR;
            case var _ when name.Equals("MAG B660M MORTAR DDR4 (MS-7D42)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B660M_MORTAR_DDR4;
            case var _ when name.Equals("MAG B660M MORTAR MAX WIFI DDR4 (MS-7D97)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B660M_MORTAR_MAX_WIFI_DDR4;
            case var _ when name.Equals("MAG B660M MORTAR WIFI (MS-7D42)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B660M_MORTAR_WIFI;
            case var _ when name.Equals("MAG B660M MORTAR WIFI DDR4 (MS-7D42)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B660M_MORTAR_WIFI_DDR4;
            case var _ when name.Equals("MAG B660 TOMAHAWK WIFI DDR4 (MS-7D41)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B660_TOMAHAWK_WIFI_DDR4;
            case var _ when name.Equals("MAG B760M MORTAR (MS-7E01)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B760M_MORTAR;
            case var _ when name.Equals("MAG B760M MORTAR DDR4 (MS-7E01)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B760M_MORTAR_DDR4;
            case var _ when name.Equals("MAG B760M MORTAR II (MS-7E13)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B760M_MORTAR_II;
            case var _ when name.Equals("MAG B760M MORTAR MAX WIFI (MS-7E01)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B760M_MORTAR_MAX_WIFI;
            case var _ when name.Equals("MAG B760M MORTAR WIFI (MS-7E01)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B760M_MORTAR_WIFI;
            case var _ when name.Equals("MAG B760M MORTAR WIFI DDR4 (MS-7E01)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B760M_MORTAR_WIFI_DDR4;
            case var _ when name.Equals("MAG B760M MORTAR WIFI II (MS-7E13)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B760M_MORTAR_WIFI_II;
            case var _ when name.Equals("MAG B760 TOMAHAWK WIFI (MS-7D96)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B760_TOMAHAWK_WIFI;
            case var _ when name.Equals("MAG B760 TOMAHAWK WIFI DDR4 (MS-7D96)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B760_TOMAHAWK_WIFI_DDR4;
            case var _ when name.Equals("MAG H670 TOMAHAWK WIFI DDR4 (MS-7D25)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("MAG H670 TOMAHAWK WIFI DDR4(MS-7D25)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_H670_TOMAHAWK_WIFI_DDR4;
            case var _ when name.Equals("MAG Z690 TOMAHAWK WIFI (MS-7D32)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_Z690_TOMAHAWK_WIFI;
            case var _ when name.Equals("MAG Z690 TOMAHAWK WIFI DDR4 (MS-7D32)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_Z690_TOMAHAWK_WIFI_DDR4;
            case var _ when name.Equals("MAG Z690 TORPEDO (MS-7D32)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_Z690_TORPEDO;
            case var _ when name.Equals("MAG Z790 TOMAHAWK MAX WIFI (MS-7E25)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_Z790_TOMAHAWK_MAX_WIFI;
            case var _ when name.Equals("MAG Z790 TOMAHAWK WIFI (MS-7D91)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_Z790_TOMAHAWK_WIFI;
            case var _ when name.Equals("MAG Z790 TOMAHAWK WIFI DDR4 (MS-7D91)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_Z790_TOMAHAWK_WIFI_DDR4;
            case var _ when name.Equals("MB-SI-H610V3 (MS-7D46)", StringComparison.OrdinalIgnoreCase):
                return Model.MB_SI_H610V3;
            case var _ when name.Equals("MEG Z690I UNIFY (MS-7D29)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_Z690I_UNIFY;
            case var _ when name.Equals("MEG Z690 UNIFY (MS-7D28)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_Z690_UNIFY;
            case var _ when name.Equals("MEG Z790 ACE (MS-7D86)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_Z790_ACE;
            case var _ when name.Equals("MEG Z790 ACE MAX (MS-7D86)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_Z790_ACE_MAX;
            case var _ when name.Equals("MEG Z790 GODLIKE (MS-7D85)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_Z790_GODLIKE;
            case var _ when name.Equals("MPG B760I EDGE WIFI DDR4 (MS-7D40)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_B760I_EDGE_WIFI_DDR4;
            case var _ when name.Equals("MPG Z690 CARBON EK X (MS-7D30)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z690_CARBON_EK_X;
            case var _ when name.Equals("MPG Z690 CARBON WIFI (MS-7D30)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z690_CARBON_WIFI;
            case var _ when name.Equals("MPG Z690 EDGE TI WIFI DDR4 (MS-7D31)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z690_EDGE_TI_WIFI_DDR4;
            case var _ when name.Equals("MPG Z690 EDGE WIFI (MS-7D31)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z690_EDGE_WIFI;
            case var _ when name.Equals("MPG Z690 EDGE WIFI DDR4 (MS-7D31)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z690_EDGE_WIFI_DDR4;
            case var _ when name.Equals("MPG Z690 FORCE WIFI (MS-7D30)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z690_FORCE_WIFI;
            case var _ when name.Equals("MPG Z790I EDGE WIFI (MS-7E03)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z790I_EDGE_WIFI;
            case var _ when name.Equals("MPG Z790 CARBON MAX WIFI II (MS-7D89)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z790_CARBON_MAX_WIFI_II;
            case var _ when name.Equals("MPG Z790 CARBON WIFI (MS-7D89)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z790_CARBON_WIFI;
            case var _ when name.Equals("MPG Z790 CARBON WIFI II (MS-7D89)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z790_CARBON_WIFI_II;
            case var _ when name.Equals("MPG Z790 EDGE MH EDITION (MS-7E25)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z790_EDGE_MH_EDITION;
            case var _ when name.Equals("MPG Z790 EDGE MONSTER HUNTER EDITION (MS-7E25)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z790_EDGE_MONSTER_HUNTER_EDITION;
            case var _ when name.Equals("MPG Z790 EDGE TI MAX WIFI (MS-7E25)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z790_EDGE_TI_MAX_WIFI;
            case var _ when name.Equals("MPG Z790 EDGE WIFI (MS-7D91)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z790_EDGE_WIFI;
            case var _ when name.Equals("MPG Z790 EDGE WIFI DDR4 (MS-7D91)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z790_EDGE_WIFI_DDR4;
            case var _ when name.Equals("PRO B660M-A (MS-7D43)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660M_A;
            case var _ when name.Equals("PRO B660M-A CEC WIFI DDR4 (MS-7D37)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660M_A_CEC_WIFI_DDR4;
            case var _ when name.Equals("PRO B660M-A DDR4 (MS-7D43)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660M_A_DDR4;
            case var _ when name.Equals("PRO B660M-A WIFI (MS-7D43)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660M_A_WIFI;
            case var _ when name.Equals("PRO B660M-A WIFI DDR4 (MS-7D43)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660M_A_WIFI_DDR4;
            case var _ when name.Equals("PRO B660M-B DDR4 (MS-7D45)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660M_B_DDR4;
            case var _ when name.Equals("PRO B660M-E DDR4 (MS-7D46)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660M_E_DDR4;
            case var _ when name.Equals("PRO B660M-G DDR4 (MS-7D45)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660M_G_DDR4;
            case var _ when name.Equals("PRO B660M-P DDR4 (MS-7D24)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660M_P_DDR4;
            case var _ when name.Equals("PRO B660M-P WIFI DDR4 (MS-7D24)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660M_P_WIFI_DDR4;
            case var _ when name.Equals("PRO B660M-VC WIFI DDR4 (MS-7D37)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660M_VC_WIFI_DDR4;
            case var _ when name.Equals("PRO B660-A DDR4 (MS-7D59)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660_A_DDR4;
            case var _ when name.Equals("PRO B760M-A DDR4 (MS-7D99)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760M_A_DDR4;
            case var _ when name.Equals("PRO B760M-A DDR4 II (MS-7D99)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760M_A_DDR4_II;
            case var _ when name.Equals("PRO B760M-A WIFI (MS-7D99)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760M_A_WIFI;
            case var _ when name.Equals("PRO B760M-A WIFI DDR4 (MS-7D99)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760M_A_WIFI_DDR4;
            case var _ when name.Equals("PRO B760M-A WIFI DDR4 II (MS-7D99)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760M_A_WIFI_DDR4_II;
            case var _ when name.Equals("PRO B760M-B (MS-7D90)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760M_B;
            case var _ when name.Equals("PRO B760M-G (MS-7D90)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760M_G;
            case var _ when name.Equals("PRO B760M-G DDR4 (MS-7D90)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760M_G_DDR4;
            case var _ when name.Equals("PRO B760M-G WIFI DDR4 (MS-7D90)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760M_G_WIFI_DDR4;
            case var _ when name.Equals("PRO B760M-P (MS-7E02)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760M_P;
            case var _ when name.Equals("PRO B760M-P DDR4 (MS-7E02)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760M_P_DDR4;
            case var _ when name.Equals("PRO B760-P DDR4 (MS-7D98)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760_P_DDR4;
            case var _ when name.Equals("PRO B760-P WIFI (MS-7D98)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760_P_WIFI;
            case var _ when name.Equals("PRO B760-P WIFI DDR4 (MS-7D98)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760_P_WIFI_DDR4;
            case var _ when name.Equals("PRO B760-VC (MS-7D98)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760_VC;
            case var _ when name.Equals("PRO B760-VC WIFI (MS-7D98)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760_VC_WIFI;
            case var _ when name.Equals("PRO B760-VC WIFI 7 BULK (MS-7D98)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760_VC_WIFI_7_BULK;
            case var _ when name.Equals("PRO B760-VC WIFI II (MS-7D98)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760_VC_WIFI_II;
            case var _ when name.Equals("PRO B760-VC WIFI III (MS-7D98)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760_VC_WIFI_III;
            case var _ when name.Equals("PRO B760-VC WIFI II[MIA WHITE] (MS-7D98)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760_VC_WIFI_II_MIA_WHITE;
            case var _ when name.Equals("PRO B760-VC WIFI IV (MS-7D98)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760_VC_WIFI_IV;
            case var _ when name.Equals("PRO H610M-B DDR4 (MS-7D46)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H610M_B_DDR4;
            case var _ when name.Equals("PRO H610M-E DDR4 (MS-7D48)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H610M_E_DDR4;
            case var _ when name.Equals("PRO H610M-G DDR4 (MS-7D46)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H610M_G_DDR4;
            case var _ when name.Equals("PRO H610M-G WIFI DDR4 (MS-7D46)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H610M_G_WIFI_DDR4;
            case var _ when name.Equals("PRO H610M-S DDR4 (MS-7E44)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H610M_S_DDR4;
            case var _ when name.Equals("PRO Z690-A (MS-7D25)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z690_A;
            case var _ when name.Equals("PRO Z690-A DDR4 (MS-7D25)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("PRO Z690-A DDR4(MS-7D25)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z690_A_DDR4;
            case var _ when name.Equals("PRO Z690-A WIFI (MS-7D25)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z690_A_WIFI;
            case var _ when name.Equals("PRO Z690-A WIFI DDR4 (MS-7D25)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("PRO Z690-A WIFI DDR4(MS-7D25)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z690_A_WIFI_DDR4;
            case var _ when name.Equals("PRO Z690-P DDR4 (MS-7D36)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z690_P_DDR4;
            case var _ when name.Equals("PRO Z790-A MAX WIFI (MS-7E07)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z790_A_MAX_WIFI;
            case var _ when name.Equals("PRO Z790-A WIFI (MS-7E07)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z790_A_WIFI;
            case var _ when name.Equals("PRO Z790-A WIFI DDR4 (MS-7E07)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z790_A_WIFI_DDR4;
            case var _ when name.Equals("PRO Z790-P (MS-7E06)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z790_P;
            case var _ when name.Equals("PRO Z790-P DDR4 (MS-7E06)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z790_P_DDR4;
            case var _ when name.Equals("PRO Z790-P WIFI (MS-7E06)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z790_P_WIFI;
            case var _ when name.Equals("PRO Z790-P WIFI DDR4 (MS-7E06)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z790_P_WIFI_DDR4;
            case var _ when name.Equals("PRO Z790-S WIFI (MS-7D88)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z790_S_WIFI;
            case var _ when name.Equals("PRO Z790-VC WIFI (MS-7D33)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z790_VC_WIFI;
            case var _ when name.Equals("PRO Z790-VC WIFI II (MS-7D33)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z790_VC_WIFI_II;
            case var _ when name.Equals("PRO Z790-VC WIFI[MIA WHITE] (MS-7D33)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z790_VC_WIFI_MIA_WHITE;
            case var _ when name.Equals("Z790MPOWER (MS-7E01)", StringComparison.OrdinalIgnoreCase):
                return Model.Z790MPOWER;
            case var _ when name.Equals("Z790 GAMING PLUS WIFI (MS-7E06)", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_GAMING_PLUS_WIFI;
            case var _ when name.Equals("Z790 GAMING PLUS WIFI7 (MS-7E06)", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_GAMING_PLUS_WIFI7;
            case var _ when name.Equals("Z790 GAMING PRO WIFI (MS-7D93)", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_GAMING_PRO_WIFI;
            case var _ when name.Equals("Z790-S01 (MS-7D88)", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_S01;
            case var _ when name.Equals("A520M-A PRO (MS-7C96)", StringComparison.OrdinalIgnoreCase):
                return Model.A520M_A_PRO;
            case var _ when name.Equals("A520M PRO (MS-7D14)", StringComparison.OrdinalIgnoreCase):
                return Model.A520M_PRO;
            case var _ when name.Equals("A520M PRO-VH (MS-7C96)", StringComparison.OrdinalIgnoreCase):
                return Model.A520M_PRO_VH;
            case var _ when name.Equals("B450M-A PRO MAX II (MS-7C52)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_A_PRO_MAX_II;
            case var _ when name.Equals("B550M-A PRO (MS-7C96)", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_A_PRO;
            case var _ when name.Equals("B550M PRO (MS-7D14)", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_PRO;
            case var _ when name.Equals("B550M PRO-DASH (MS-7C95)", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_PRO_DASH;
            case var _ when name.Equals("B550M PRO-VDH (MS-7C95)", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_PRO_VDH;
            case var _ when name.Equals("B550M PRO-VDH WIFI (MS-7C95)", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_PRO_VDH_WIFI;
            case var _ when name.Equals("B550M PRO-VDH WIFI6 (MS-7C95)", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_PRO_VDH_WIFI6;
            case var _ when name.Equals("B550M PRO-VDH WIFI [CEC] (MS-7C95)", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_PRO_VDH_WIFI_CEC;
            case var _ when name.Equals("B550 GAMING WIFI (MS-7C56)", StringComparison.OrdinalIgnoreCase):
                return Model.B550_GAMING_WIFI;
            case var _ when name.Equals("MAG A520M VECTOR WIFI (MS-7D14)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_A520M_VECTOR_WIFI;
            case var _ when name.Equals("MAG B550M BAZOOKA (MS-7C95)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B550M_BAZOOKA;
            case var _ when name.Equals("MAG B550M MORTAR (MS-7C94)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B550M_MORTAR;
            case var _ when name.Equals("MAG B550M MORTAR MAX (MS-7C94)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B550M_MORTAR_MAX;
            case var _ when name.Equals("MAG B550M MORTAR MAX WIFI (MS-7C94)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B550M_MORTAR_MAX_WIFI;
            case var _ when name.Equals("MAG B550M MORTAR WIFI (MS-7C94)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B550M_MORTAR_WIFI;
            case var _ when name.Equals("MAG B550 TOMAHAWK (MS-7C91)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B550_TOMAHAWK;
            case var _ when name.Equals("MAG B550 TOMAHAWK MAX WIFI (MS-7C91)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B550_TOMAHAWK_MAX_WIFI;
            case var _ when name.Equals("MAG B550 TORPEDO (MS-7C91)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B550_TORPEDO;
            case var _ when name.Equals("MEG B550 UNIFY (MS-7D13)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_B550_UNIFY;
            case var _ when name.Equals("MEG B550 UNIFY-X (MS-7D13)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_B550_UNIFY_X;
            case var _ when name.Equals("MEG X570S ACE MAX (MS-7D50)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_X570S_ACE_MAX;
            case var _ when name.Equals("MPG B550I GAMING EDGE MAX WIFI (MS-7C92)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_B550I_GAMING_EDGE_MAX_WIFI;
            case var _ when name.Equals("MPG B550I GAMING EDGE WIFI (MS-7C92)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_B550I_GAMING_EDGE_WIFI;
            case var _ when name.Equals("MPG B550 GAMING CARBON WIFI (MS-7C90)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_B550_GAMING_CARBON_WIFI;
            case var _ when name.Equals("MPG B550 GAMING EDGE WIFI (MS-7C91)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_B550_GAMING_EDGE_WIFI;
            case var _ when name.Equals("MPG X570S CARBON MAX WIFI (MS-7D52)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_X570S_CARBON_MAX_WIFI;
            case var _ when name.Equals("MPG X570S EDGE MAX WIFI (MS-7D53)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_X570S_EDGE_MAX_WIFI;
            case var _ when name.Equals("PRO B550M-VC WIFI (MS-7C95)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B550M_VC_WIFI;
            case var _ when name.Equals("B650M APE WIFI (MS-7E09)", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_APE_WIFI;
            case var _ when name.Equals("B650M BOMBER WIFI (MS-7E30)", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_BOMBER_WIFI;
            case var _ when name.Equals("B650M PROJECT ZERO (MS-7E09)", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_PROJECT_ZERO;
            case var _ when name.Equals("B650 GAMING PLUS (MS-7E26)", StringComparison.OrdinalIgnoreCase):
                return Model.B650_GAMING_PLUS;
            case var _ when name.Equals("B650 GAMING PLUS WIFI (MS-7E26)", StringComparison.OrdinalIgnoreCase):
                return Model.B650_GAMING_PLUS_WIFI;
            case var _ when name.Equals("MAG B650M MORTAR (MS-7D76)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B650M_MORTAR;
            case var _ when name.Equals("MAG B650M MORTAR WIFI (MS-7D76)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B650M_MORTAR_WIFI;
            case var _ when name.Equals("MAG X670E TOMAHAWK WIFI (MS-7E12)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_X670E_TOMAHAWK_WIFI;
            case var _ when name.Equals("MEG X670E ACE (MS-7D69)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_X670E_ACE;
            case var _ when name.Equals("MPG B650I EDGE WIFI (MS-7D73)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_B650I_EDGE_WIFI;
            case var _ when name.Equals("MPG B650 CARBON WIFI (MS-7D74)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_B650_CARBON_WIFI;
            case var _ when name.Equals("MPG B650 EDGE WIFI (MS-7E10)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_B650_EDGE_WIFI;
            case var _ when name.Equals("MPG X670E CARBON WIFI (MS-7D70)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_X670E_CARBON_WIFI;
            case var _ when name.Equals("PRO A620M-E (MS-7E28)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_A620M_E;
            case var _ when name.Equals("PRO A620M-E II (MS-7E28)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_A620M_E_II;
            case var _ when name.Equals("PRO B650M-A (MS-7D77)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B650M_A;
            case var _ when name.Equals("PRO B650M-A WIFI (MS-7D77)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B650M_A_WIFI;
            case var _ when name.Equals("PRO B650M-B (MS-7E28)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B650M_B;
            case var _ when name.Equals("PRO B650M-P (MS-7E27)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B650M_P;
            case var _ when name.Equals("PRO B650-A WIFI (MS-7D75)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B650_A_WIFI;
            case var _ when name.Equals("PRO B650-P WIFI (MS-7D78)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B650_P_WIFI;
            case var _ when name.Equals("PRO B650-S (MS-7E26)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B650_S;
            case var _ when name.Equals("PRO B650-S WIFI (MS-7E26)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B650_S_WIFI;
            case var _ when name.Equals("PRO B650-VC WIFI (MS-7D78)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B650_VC_WIFI;
            case var _ when name.Equals("PRO X670-P WIFI (MS-7D67)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_X670_P_WIFI;
            case var _ when name.Equals("X670E GAMING PLUS WIFI (MS-7E16)", StringComparison.OrdinalIgnoreCase):
                return Model.X670E_GAMING_PLUS_WIFI;
            case var _ when name.Equals("B360M BAZOOKA (MS-7B24)", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_BAZOOKA;
            case var _ when name.Equals("B360M FIRE (MS-7B53)", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_FIRE;
            case var _ when name.Equals("B360M GAMING PLUS (MS-7B19)", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_GAMING_PLUS;
            case var _ when name.Equals("B360M ICAFE (MS-7B53)", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_ICAFE;
            case var _ when name.Equals("B360M MORTAR (MS-7B23)", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_MORTAR;
            case var _ when name.Equals("B360M MORTAR ILYA MUROMETS (MS-7B23)", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_MORTAR_ILYA_MUROMETS;
            case var _ when name.Equals("B360M PRO-VD (MS-7B53)", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_PRO_VD;
            case var _ when name.Equals("B360M PRO-VH (MS-7B53)", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_PRO_VH;
            case var _ when name.Equals("B360M WIND (MS-7B53)", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_WIND;
            case var _ when name.Equals("B360-A PRO (MS-7B22)", StringComparison.OrdinalIgnoreCase):
                return Model.B360_A_PRO;
            case var _ when name.Equals("B360 GAMING ARCTIC (MS-7B22)", StringComparison.OrdinalIgnoreCase):
                return Model.B360_GAMING_ARCTIC;
            case var _ when name.Equals("B360 GAMING PLUS (MS-7B22)", StringComparison.OrdinalIgnoreCase):
                return Model.B360_GAMING_PLUS;
            case var _ when name.Equals("B360 GAMING PRO CARBON (MS-7B16)", StringComparison.OrdinalIgnoreCase):
                return Model.B360_GAMING_PRO_CARBON;
            case var _ when name.Equals("B365M FIRE (MS-7C31)", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_FIRE;
            case var _ when name.Equals("B365M PLUS (MS-7C31)", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_PLUS;
            case var _ when name.Equals("B365M PRO-VD (MS-7C31)", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_PRO_VD;
            case var _ when name.Equals("B365M PRO-VDH (MS-7C39)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B365M PRO-VDH(MS-7C39)", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_PRO_VDH;
            case var _ when name.Equals("B365M PRO-VH (MS-7C31)", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_PRO_VH;
            case var _ when name.Equals("B365M WIND (MS-7C31)", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_WIND;
            case var _ when name.Equals("Creator X299 (MS-7B96)", StringComparison.OrdinalIgnoreCase):
                return Model.CREATOR_X299;
            case var _ when name.Equals("H310M FIRE PLUS (MS-7C13)", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_FIRE_PLUS;
            case var _ when name.Equals("H310M PRO-D (MS-7B33)", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_PRO_D;
            case var _ when name.Equals("H310M PRO-M2 (MS-7B28)", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_PRO_M2;
            case var _ when name.Equals("H310M PRO-M2 PLUS (MS-7C08)", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_PRO_M2_PLUS;
            case var _ when name.Equals("H310M PRO-VD (MS-7B33)", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_PRO_VD;
            case var _ when name.Equals("H310M PRO-VDH (MS-7B29)", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_PRO_VDH;
            case var _ when name.Equals("H310M PRO-VDH PLUS (MS-7C09)", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_PRO_VDH_PLUS;
            case var _ when name.Equals("H310M PRO-VD PLUS (MS-7C13)", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_PRO_VD_PLUS;
            case var _ when name.Equals("H310M PRO-VH (MS-7B33)", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_PRO_VH;
            case var _ when name.Equals("H310M PRO-VH PLUS (MS-7C13)", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_PRO_VH_PLUS;
            case var _ when name.Equals("H310M PRO-VH V2 (MS-7C13)", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_PRO_VH_V2;
            case var _ when name.Equals("H310M WATER PLUS (MS-7C13)", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_WATER_PLUS;
            case var _ when name.Equals("H310-F PRO (MS-7B25)", StringComparison.OrdinalIgnoreCase):
                return Model.H310_F_PRO;
            case var _ when name.Equals("H370-A PRO (MS-7B22)", StringComparison.OrdinalIgnoreCase):
                return Model.H370_A_PRO;
            case var _ when name.Equals("H370 GAMING ARCTIC (MS-7B22)", StringComparison.OrdinalIgnoreCase):
                return Model.H370_GAMING_ARCTIC;
            case var _ when name.Equals("H370 GAMING PLUS (MS-7B22)", StringComparison.OrdinalIgnoreCase):
                return Model.H370_GAMING_PLUS;
            case var _ when name.Equals("H370 GAMING PRO CARBON (MS-7B16)", StringComparison.OrdinalIgnoreCase):
                return Model.H370_GAMING_PRO_CARBON;
            case var _ when name.Equals("H510M PLUS V3 (MS-7E05)", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_PLUS_V3;
            case var _ when name.Equals("MAG B365M MORTAR (MS-7C67)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("MAG B365M MORTAR(MS-7C67)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B365M_MORTAR;
            case var _ when name.Equals("MAG Z390M MORTAR (MS-7C00)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_Z390M_MORTAR;
            case var _ when name.Equals("MAG Z390 TOMAHAWK (MS-7B18)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_Z390_TOMAHAWK;
            case var _ when name.Equals("MEG X299 CREATION (MS-7C06)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_X299_CREATION;
            case var _ when name.Equals("MEG Z390 ACE (MS-7B12)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_Z390_ACE;
            case var _ when name.Equals("MEG Z390 GODLIKE (MS-7B10)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_Z390_GODLIKE;
            case var _ when name.Equals("MPG Z390I GAMING EDGE AC (MS-7C04)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z390I_GAMING_EDGE_AC;
            case var _ when name.Equals("MPG Z390M GAMING EDGE AC (MS-7B50)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z390M_GAMING_EDGE_AC;
            case var _ when name.Equals("MPG Z390 GAMING PLUS (MS-7B51)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z390_GAMING_PLUS;
            case var _ when name.Equals("MPG Z390 GAMING PRO CARBON (MS-7B17)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z390_GAMING_PRO_CARBON;
            case var _ when name.Equals("MPG Z390 GAMING PRO CARBON AC (MS-7B17)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z390_GAMING_PRO_CARBON_AC;
            case var _ when name.Equals("PRO H510M-B (MS-7E05)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H510M_B;
            case var _ when name.Equals("X299M-A PRO (MS-7B40)", StringComparison.OrdinalIgnoreCase):
                return Model.X299M_A_PRO;
            case var _ when name.Equals("X299 GAMING M7 ACK (MS-7A90)", StringComparison.OrdinalIgnoreCase):
                return Model.X299_GAMING_M7_ACK;
            case var _ when name.Equals("X299 GAMING PRO CARBON (MS-7A95)", StringComparison.OrdinalIgnoreCase):
                return Model.X299_GAMING_PRO_CARBON;
            case var _ when name.Equals("X299 GAMING PRO CARBON AC (MS-7A95)", StringComparison.OrdinalIgnoreCase):
                return Model.X299_GAMING_PRO_CARBON_AC;
            case var _ when name.Equals("X299 PRO (MS-7B94)", StringComparison.OrdinalIgnoreCase):
                return Model.X299_PRO;
            case var _ when name.Equals("X299 PRO 10G (MS-7B94)", StringComparison.OrdinalIgnoreCase):
                return Model.X299_PRO_10G;
            case var _ when name.Equals("X299 RAIDER (MS-7A94)", StringComparison.OrdinalIgnoreCase):
                return Model.X299_RAIDER;
            case var _ when name.Equals("X299-S01 (MS-7A94)", StringComparison.OrdinalIgnoreCase):
                return Model.X299_S01;
            case var _ when name.Equals("X299 SLI PLUS (MS-7A93)", StringComparison.OrdinalIgnoreCase):
                return Model.X299_SLI_PLUS;
            case var _ when name.Equals("X299 TOMAHAWK (MS-7B05)", StringComparison.OrdinalIgnoreCase):
                return Model.X299_TOMAHAWK;
            case var _ when name.Equals("X299 TOMAHAWK AC (MS-7B05)", StringComparison.OrdinalIgnoreCase):
                return Model.X299_TOMAHAWK_AC;
            case var _ when name.Equals("X299 XPOWER GAMING AC (MS-7A91)", StringComparison.OrdinalIgnoreCase):
                return Model.X299_XPOWER_GAMING_AC;
            case var _ when name.Equals("Z370I GAMING PRO CARBON AC (MS-7B43)", StringComparison.OrdinalIgnoreCase):
                return Model.Z370I_GAMING_PRO_CARBON_AC;
            case var _ when name.Equals("Z370M GAMING PRO AC (MS-7B44)", StringComparison.OrdinalIgnoreCase):
                return Model.Z370M_GAMING_PRO_AC;
            case var _ when name.Equals("Z370M MORTAR (MS-7B54)", StringComparison.OrdinalIgnoreCase):
                return Model.Z370M_MORTAR;
            case var _ when name.Equals("Z370-A PRO (MS-7B48)", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_A_PRO;
            case var _ when name.Equals("Z370 GAMING M5 (MS-7B58)", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_GAMING_M5;
            case var _ when name.Equals("Z370 GAMING PLUS (MS-7B61)", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_GAMING_PLUS;
            case var _ when name.Equals("Z370 GAMING PRO CARBON (MS-7B45)", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_GAMING_PRO_CARBON;
            case var _ when name.Equals("Z370 GAMING PRO CARBON AC (MS-7B45)", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_GAMING_PRO_CARBON_AC;
            case var _ when name.Equals("Z370 KRAIT GAMING (MS-7B46)", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_KRAIT_GAMING;
            case var _ when name.Equals("Z370 OC GAMING (MS-7B73)", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_OC_GAMING;
            case var _ when name.Equals("Z370 PC PRO (MS-7B49)", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_PC_PRO;
            case var _ when name.Equals("Z370 SLI PLUS (MS-7B46)", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_SLI_PLUS;
            case var _ when name.Equals("Z370 TOMAHAWK (MS-7B47)", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_TOMAHAWK;
            case var _ when name.Equals("Z390-A PRO (MS-7B98)", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_A_PRO;
            case var _ when name.Equals("B150A GAMING PRO (MS-7978)", StringComparison.OrdinalIgnoreCase):
                return Model.B150A_GAMING_PRO;
            case var _ when name.Equals("B150I GAMING PRO (MS-7995)", StringComparison.OrdinalIgnoreCase):
                return Model.B150I_GAMING_PRO;
            case var _ when name.Equals("B150I GAMING PRO AC (MS-7995)", StringComparison.OrdinalIgnoreCase):
                return Model.B150I_GAMING_PRO_AC;
            case var _ when name.Equals("B150M BAZOOKA (MS-7982)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_BAZOOKA;
            case var _ when name.Equals("B150M BAZOOKA PLUS (MS-7A46)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_BAZOOKA_PLUS;
            case var _ when name.Equals("B150M ECO (MS-7994)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_ECO;
            case var _ when name.Equals("B150M G1 GAMER (MS-7996)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_G1_GAMER;
            case var _ when name.Equals("B150M GAMING PRO (MS-7994)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_GAMING_PRO;
            case var _ when name.Equals("B150M-ICAFE (MS-7996)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_ICAFE;
            case var _ when name.Equals("B150M-ICAFE D3 (MS-7981)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_ICAFE_D3;
            case var _ when name.Equals("B150M MORTAR (MS-7972)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_MORTAR;
            case var _ when name.Equals("B150M MORTAR ARCTIC (MS-7A45)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_MORTAR_ARCTIC;
            case var _ when name.Equals("B150M NANO (MS-7996)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_NANO;
            case var _ when name.Equals("B150M Night Elf (MS-7979)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_NIGHT_ELF;
            case var _ when name.Equals("B150M PRO-D (MS-7996)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_PRO_D;
            case var _ when name.Equals("B150M PRO-DDP (MS-7975)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_PRO_DDP;
            case var _ when name.Equals("B150M PRO-DH (MS-7982)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_PRO_DH;
            case var _ when name.Equals("B150M PRO Nano (MS-7996)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_PRO_NANO;
            case var _ when name.Equals("B150M PRO-VD (MS-7996)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_PRO_VD;
            case var _ when name.Equals("B150M PRO-VDH (MS-7982)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_PRO_VDH;
            case var _ when name.Equals("B150M PRO-VDH D3 (MS-7982)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_PRO_VDH_D3;
            case var _ when name.Equals("B150M PRO-VD D3 (MS-7981)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_PRO_VD_D3;
            case var _ when name.Equals("B150M PRO-VH (MS-7996)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_PRO_VH;
            case var _ when name.Equals("B150M PRO-VH D3 (MS-7981)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_PRO_VH_D3;
            case var _ when name.Equals("B150M-VP (MS-7996)", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_VP;
            case var _ when name.Equals("B150 GAMING M3 (MS-7978)", StringComparison.OrdinalIgnoreCase):
                return Model.B150_GAMING_M3;
            case var _ when name.Equals("B150 PC MATE (MS-7971)", StringComparison.OrdinalIgnoreCase):
                return Model.B150_PC_MATE;
            case var _ when name.Equals("B250I GAMING PRO AC (MS-7A67)", StringComparison.OrdinalIgnoreCase):
                return Model.B250I_GAMING_PRO_AC;
            case var _ when name.Equals("B250I PRO (MS-7A67)", StringComparison.OrdinalIgnoreCase):
                return Model.B250I_PRO;
            case var _ when name.Equals("B250M BAZOOKA (MS-7A70)", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_BAZOOKA;
            case var _ when name.Equals("B250M BAZOOKA PLUS (MS-7A70)", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_BAZOOKA_PLUS;
            case var _ when name.Equals("B250M-D (MS-7A74)", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_D;
            case var _ when name.Equals("B250M-E (MS-7A74)", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_E;
            case var _ when name.Equals("B250M-F (MS-7A74)", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_F;
            case var _ when name.Equals("B250M G1 GAMER (MS-7A74)", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_G1_GAMER;
            case var _ when name.Equals("B250M GAMING PRO (MS-7A65)", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_GAMING_PRO;
            case var _ when name.Equals("B250M ICAFE (MS-7A74)", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_ICAFE;
            case var _ when name.Equals("B250M MORTAR (MS-7A69)", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_MORTAR;
            case var _ when name.Equals("B250M NANO (MS-7A74)", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_NANO;
            case var _ when name.Equals("B250M PRO-V (MS-7A74)", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_PRO_V;
            case var _ when name.Equals("B250M PRO-VD (MS-7A74)", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_PRO_VD;
            case var _ when name.Equals("B250M PRO-VDH (MS-7A70)", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_PRO_VDH;
            case var _ when name.Equals("B250M PRO-VH (MS-7A74)", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_PRO_VH;
            case var _ when name.Equals("B250 GAMING M3 (MS-7A62)", StringComparison.OrdinalIgnoreCase):
                return Model.B250_GAMING_M3;
            case var _ when name.Equals("B250 GAMING PRO CARBON (MS-7A64)", StringComparison.OrdinalIgnoreCase):
                return Model.B250_GAMING_PRO_CARBON;
            case var _ when name.Equals("B250 PC MATE (MS-7A72)", StringComparison.OrdinalIgnoreCase):
                return Model.B250_PC_MATE;
            case var _ when name.Equals("C236A WORKSTATION (MS-7998)", StringComparison.OrdinalIgnoreCase):
                return Model.C236A_WORKSTATION;
            case var _ when name.Equals("CSM-B150M PRO-VDH (MS-7982)", StringComparison.OrdinalIgnoreCase):
                return Model.CSM_B150M_PRO_VDH;
            case var _ when name.Equals("E3M WORKSTATION V5 (MS-7A44)", StringComparison.OrdinalIgnoreCase):
                return Model.E3M_WORKSTATION_V5;
            case var _ when name.Equals("H110I PRO (MS-7995)", StringComparison.OrdinalIgnoreCase):
                return Model.H110I_PRO;
            case var _ when name.Equals("H110I PRO AC (MS-7995)", StringComparison.OrdinalIgnoreCase):
                return Model.H110I_PRO_AC;
            case var _ when name.Equals("H110I-S01 (MS-7995)", StringComparison.OrdinalIgnoreCase):
                return Model.H110I_S01;
            case var _ when name.Equals("H110M ECO (MS-7994)", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_ECO;
            case var _ when name.Equals("H110M GAMING (MS-7994)", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_GAMING;
            case var _ when name.Equals("H110M NANO (MS-7996)", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_NANO;
            case var _ when name.Equals("H110M PRO-A (MS-7A15)", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_PRO_A;
            case var _ when name.Equals("H110M PRO-D (MS-7996)", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_PRO_D;
            case var _ when name.Equals("H110M PRO-V (MS-7A15)", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_PRO_V;
            case var _ when name.Equals("H110M PRO-VD (MS-7996)", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_PRO_VD;
            case var _ when name.Equals("H110M PRO-VD PLUS (MS-7A15)", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_PRO_VD_PLUS;
            case var _ when name.Equals("H110M PRO-VH (MS-7996)", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_PRO_VH;
            case var _ when name.Equals("H110M PRO-VHL (MS-7990)", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_PRO_VHL;
            case var _ when name.Equals("H110M PRO-VH PLUS (MS-7A15)", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_PRO_VH_PLUS;
            case var _ when name.Equals("H110M WATER (MS-7A15)", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_WATER;
            case var _ when name.Equals("H110 PC MATE (MS-7991)", StringComparison.OrdinalIgnoreCase):
                return Model.H110_PC_MATE;
            case var _ when name.Equals("H170A GAMING PRO (MS-7978)", StringComparison.OrdinalIgnoreCase):
                return Model.H170A_GAMING_PRO;
            case var _ when name.Equals("H170A PC MATE (MS-7971)", StringComparison.OrdinalIgnoreCase):
                return Model.H170A_PC_MATE;
            case var _ when name.Equals("H170I PRO AC (MS-7995)", StringComparison.OrdinalIgnoreCase):
                return Model.H170I_PRO_AC;
            case var _ when name.Equals("H170M PRO-DH (MS-7982)", StringComparison.OrdinalIgnoreCase):
                return Model.H170M_PRO_DH;
            case var _ when name.Equals("H170M PRO-VDH (MS-7982)", StringComparison.OrdinalIgnoreCase):
                return Model.H170M_PRO_VDH;
            case var _ when name.Equals("H170 GAMING M3 (MS-7978)", StringComparison.OrdinalIgnoreCase):
                return Model.H170_GAMING_M3;
            case var _ when name.Equals("H270I GAMING PRO AC (MS-7A67)", StringComparison.OrdinalIgnoreCase):
                return Model.H270I_GAMING_PRO_AC;
            case var _ when name.Equals("H270M BAZOOKA (MS-7A70)", StringComparison.OrdinalIgnoreCase):
                return Model.H270M_BAZOOKA;
            case var _ when name.Equals("H270-A PRO (MS-7A71)", StringComparison.OrdinalIgnoreCase):
                return Model.H270_A_PRO;
            case var _ when name.Equals("H270 GAMING M3 (MS-7A62)", StringComparison.OrdinalIgnoreCase):
                return Model.H270_GAMING_M3;
            case var _ when name.Equals("H270 GAMING PRO CARBON (MS-7A64)", StringComparison.OrdinalIgnoreCase):
                return Model.H270_GAMING_PRO_CARBON;
            case var _ when name.Equals("H270 PC MATE (MS-7A72)", StringComparison.OrdinalIgnoreCase):
                return Model.H270_PC_MATE;
            case var _ when name.Equals("H270 TOMAHAWK ARCTIC (MS-7A68)", StringComparison.OrdinalIgnoreCase):
                return Model.H270_TOMAHAWK_ARCTIC;
            case var _ when name.Equals("X99A GAMING 7 (MS-7885)", StringComparison.OrdinalIgnoreCase):
                return Model.X99A_GAMING_7;
            case var _ when name.Equals("X99A GAMING 9 ACK (MS-7882)", StringComparison.OrdinalIgnoreCase):
                return Model.X99A_GAMING_9_ACK;
            case var _ when name.Equals("X99A GAMING PRO CARBON (MS-7A20)", StringComparison.OrdinalIgnoreCase):
                return Model.X99A_GAMING_PRO_CARBON;
            case var _ when name.Equals("X99A GODLIKE GAMING (MS-7883)", StringComparison.OrdinalIgnoreCase):
                return Model.X99A_GODLIKE_GAMING;
            case var _ when name.Equals("X99A GODLIKE GAMING CARBON (MS-7883)", StringComparison.OrdinalIgnoreCase):
                return Model.X99A_GODLIKE_GAMING_CARBON;
            case var _ when name.Equals("X99A MPOWER (MS-7885)", StringComparison.OrdinalIgnoreCase):
                return Model.X99A_MPOWER;
            case var _ when name.Equals("X99A RAIDER (MS-7885)", StringComparison.OrdinalIgnoreCase):
                return Model.X99A_RAIDER;
            case var _ when name.Equals("X99A SLI Krait Edition (MS-7885)", StringComparison.OrdinalIgnoreCase):
                return Model.X99A_SLI_KRAIT_EDITION;
            case var _ when name.Equals("X99A SLI PLUS (MS-7885)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("X99A SLI PLUS(MS-7885)", StringComparison.OrdinalIgnoreCase):
                return Model.X99A_SLI_PLUS;
            case var _ when name.Equals("X99A TOMAHAWK (MS-7A54)", StringComparison.OrdinalIgnoreCase):
                return Model.X99A_TOMAHAWK;
            case var _ when name.Equals("X99A WORKSTATION (MS-7A54)", StringComparison.OrdinalIgnoreCase):
                return Model.X99A_WORKSTATION;
            case var _ when name.Equals("X99A XPOWER GAMING TITANIUM (MS-7A21)", StringComparison.OrdinalIgnoreCase):
                return Model.X99A_XPOWER_GAMING_TITANIUM;
            case var _ when name.Equals("X99S GAMING 7 (MS-7885)", StringComparison.OrdinalIgnoreCase):
                return Model.X99S_GAMING_7;
            case var _ when name.Equals("X99S GAMING 9 AC (MS-7882)", StringComparison.OrdinalIgnoreCase):
                return Model.X99S_GAMING_9_AC;
            case var _ when name.Equals("X99S MPOWER (MS-7885)", StringComparison.OrdinalIgnoreCase):
                return Model.X99S_MPOWER;
            case var _ when name.Equals("X99S SLI Krait Edition (MS-7885)", StringComparison.OrdinalIgnoreCase):
                return Model.X99S_SLI_KRAIT_EDITION;
            case var _ when name.Equals("X99S SLI PLUS (MS-7885)", StringComparison.OrdinalIgnoreCase):
                return Model.X99S_SLI_PLUS;
            case var _ when name.Equals("X99S XPOWER AC (MS-7881)", StringComparison.OrdinalIgnoreCase):
                return Model.X99S_XPOWER_AC;
            case var _ when name.Equals("X99-S02 (MS-7885)", StringComparison.OrdinalIgnoreCase):
                return Model.X99_S02;
            case var _ when name.Equals("Z170A-G43 PLUS (MS-7970)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_G43_PLUS;
            case var _ when name.Equals("Z170A-G45 GAMING (MS-7977)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_G45_GAMING;
            case var _ when name.Equals("Z170A GAMING M3 (MS-7978)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_GAMING_M3;
            case var _ when name.Equals("Z170A GAMING M5 (MS-7977)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_GAMING_M5;
            case var _ when name.Equals("Z170A GAMING M7 (MS-7976)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_GAMING_M7;
            case var _ when name.Equals("Z170A GAMING M9 ACK (MS-7966)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_GAMING_M9_ACK;
            case var _ when name.Equals("Z170A GAMING PRO (MS-7984)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_GAMING_PRO;
            case var _ when name.Equals("Z170A GAMING PRO CARBON (MS-7A12)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_GAMING_PRO_CARBON;
            case var _ when name.Equals("Z170A KRAIT GAMING (MS-7984)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_KRAIT_GAMING;
            case var _ when name.Equals("Z170A KRAIT GAMING 3X (MS-7A11)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_KRAIT_GAMING_3X;
            case var _ when name.Equals("Z170A PC MATE (MS-7971)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_PC_MATE;
            case var _ when name.Equals("Z170A-S02 (MS-7998)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_S02;
            case var _ when name.Equals("Z170A SLI (MS-7998)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_SLI;
            case var _ when name.Equals("Z170A SLI PLUS (MS-7998)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_SLI_PLUS;
            case var _ when name.Equals("Z170A TOMAHAWK (MS-7970)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_TOMAHAWK;
            case var _ when name.Equals("Z170A TOMAHAWK AC (MS-7970)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_TOMAHAWK_AC;
            case var _ when name.Equals("Z170A XPOWER GAMING TITANIUM EDITION (MS-7968)", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("Z170A XPOWER GAMING TITANIUM EDITION(MS-7968)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170A_XPOWER_GAMING_TITANIUM_EDITION;
            case var _ when name.Equals("Z170I GAMING PRO AC (MS-7980)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170I_GAMING_PRO_AC;
            case var _ when name.Equals("Z170M MORTAR (MS-7972)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170M_MORTAR;
            case var _ when name.Equals("Z170-A PRO (MS-7971)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_A_PRO;
            case var _ when name.Equals("Z170 KRAIT GAMING (MS-7984)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_KRAIT_GAMING;
            case var _ when name.Equals("Z170-S01 (MS-7971)", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_S01;
            case var _ when name.Equals("Z270I GAMING PRO CARBON AC (MS-7A66)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270I_GAMING_PRO_CARBON_AC;
            case var _ when name.Equals("Z270M MORTAR (MS-7A69)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270M_MORTAR;
            case var _ when name.Equals("Z270-A PRO (MS-7A71)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_A_PRO;
            case var _ when name.Equals("Z270 CAMO SQUAD (MS-7A68)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_CAMO_SQUAD;
            case var _ when name.Equals("Z270 GAMING M3 (MS-7A62)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_GAMING_M3;
            case var _ when name.Equals("Z270 GAMING M5 (MS-7A78)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_GAMING_M5;
            case var _ when name.Equals("Z270 GAMING M6 AC (MS-7A78)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_GAMING_M6_AC;
            case var _ when name.Equals("Z270 GAMING M7 (MS-7A57)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_GAMING_M7;
            case var _ when name.Equals("Z270 GAMING PLUS (MS-7A75)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_GAMING_PLUS;
            case var _ when name.Equals("Z270 GAMING PRO (MS-7A59)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_GAMING_PRO;
            case var _ when name.Equals("Z270 GAMING PRO CARBON (MS-7A63)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_GAMING_PRO_CARBON;
            case var _ when name.Equals("Z270 KRAIT GAMING (MS-7A59)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_KRAIT_GAMING;
            case var _ when name.Equals("Z270 MPOWER GAMING TITANIUM (MS-7A57)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_MPOWER_GAMING_TITANIUM;
            case var _ when name.Equals("Z270-S02 (MS-7A59)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_S02;
            case var _ when name.Equals("Z270 SLI (MS-7A59)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_SLI;
            case var _ when name.Equals("Z270 SLI PLUS (MS-7A59)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_SLI_PLUS;
            case var _ when name.Equals("Z270 TOMAHAWK (MS-7A68)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_TOMAHAWK;
            case var _ when name.Equals("Z270 TOMAHAWK ARCTIC (MS-7A68)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_TOMAHAWK_ARCTIC;
            case var _ when name.Equals("Z270 TOMAHAWK OPT BOOST (MS-7A68)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_TOMAHAWK_OPT_BOOST;
            case var _ when name.Equals("Z270 XPOWER GAMING TITANIUM (MS-7A58)", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_XPOWER_GAMING_TITANIUM;
            case var _ when name.Equals("A320M-A PRO (MS-7C51)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_A_PRO;
            case var _ when name.Equals("A320M-A PRO M2 (MS-7C52)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_A_PRO_M2;
            case var _ when name.Equals("A320M-A PRO MAX (MS-7C52)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_A_PRO_MAX;
            case var _ when name.Equals("A320M BAZOOKA (MS-7A38)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_BAZOOKA;
            case var _ when name.Equals("A320M GAMING PRO (MS-7A39)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_GAMING_PRO;
            case var _ when name.Equals("A320M GRENADE (MS-7A39)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_GRENADE;
            case var _ when name.Equals("A320M PRO-E (MS-7A36)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_PRO_E;
            case var _ when name.Equals("A320M PRO-M2 (MS-7B84)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_PRO_M2;
            case var _ when name.Equals("A320M PRO-M2 V2 (MS-7B84)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_PRO_M2_V2;
            case var _ when name.Equals("A320M PRO-VD PLUS (MS-7B38)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_PRO_VD_PLUS;
            case var _ when name.Equals("A320M PRO-VD/S (MS-7A36)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_PRO_VD_S;
            case var _ when name.Equals("A320M PRO-VD/S V2 (MS-7A36)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_PRO_VD_S_V2;
            case var _ when name.Equals("A320M PRO-VH (MS-7C52)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_PRO_VH;
            case var _ when name.Equals("A320M PRO-VH PLUS (MS-7B07)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_PRO_VH_PLUS;
            case var _ when name.Equals("A320M WATER (MS-7A36)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_WATER;
            case var _ when name.Equals("A320M Water Plus (MS-7A36)", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_WATER_PLUS;
            case var _ when name.Equals("B350I PRO AC (MS-7A40)", StringComparison.OrdinalIgnoreCase):
                return Model.B350I_PRO_AC;
            case var _ when name.Equals("B350M BAZOOKA (MS-7A38)", StringComparison.OrdinalIgnoreCase):
                return Model.B350M_BAZOOKA;
            case var _ when name.Equals("B350M GAMING PRO (MS-7A39)", StringComparison.OrdinalIgnoreCase):
                return Model.B350M_GAMING_PRO;
            case var _ when name.Equals("B350M MORTAR (MS-7A37)", StringComparison.OrdinalIgnoreCase):
                return Model.B350M_MORTAR;
            case var _ when name.Equals("B350M MORTAR ARCTIC (MS-7A37)", StringComparison.OrdinalIgnoreCase):
                return Model.B350M_MORTAR_ARCTIC;
            case var _ when name.Equals("B350M PRO-VDH (MS-7A38)", StringComparison.OrdinalIgnoreCase):
                return Model.B350M_PRO_VDH;
            case var _ when name.Equals("B350M PRO-VD PLUS (MS-7B38)", StringComparison.OrdinalIgnoreCase):
                return Model.B350M_PRO_VD_PLUS;
            case var _ when name.Equals("B350 GAMING PRO CARBON (MS-7B00)", StringComparison.OrdinalIgnoreCase):
                return Model.B350_GAMING_PRO_CARBON;
            case var _ when name.Equals("B350 KRAIT GAMING (MS-7B08)", StringComparison.OrdinalIgnoreCase):
                return Model.B350_KRAIT_GAMING;
            case var _ when name.Equals("B350 PC MATE (MS-7A34)", StringComparison.OrdinalIgnoreCase):
                return Model.B350_PC_MATE;
            case var _ when name.Equals("B350 TOMAHAWK (MS-7A34)", StringComparison.OrdinalIgnoreCase):
                return Model.B350_TOMAHAWK;
            case var _ when name.Equals("B350 TOMAHAWK ARCTIC (MS-7A34)", StringComparison.OrdinalIgnoreCase):
                return Model.B350_TOMAHAWK_ARCTIC;
            case var _ when name.Equals("B350 TOMAHAWK PLUS (MS-7B36)", StringComparison.OrdinalIgnoreCase):
                return Model.B350_TOMAHAWK_PLUS;
            case var _ when name.Equals("B450I GAMING PLUS AC (MS-7A40)", StringComparison.OrdinalIgnoreCase):
                return Model.B450I_GAMING_PLUS_AC;
            case var _ when name.Equals("B450I GAMING PLUS MAX WIFI (MS-7A40)", StringComparison.OrdinalIgnoreCase):
                return Model.B450I_GAMING_PLUS_MAX_WIFI;
            case var _ when name.Equals("B450M-A PRO MAX (MS-7C52)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_A_PRO_MAX;
            case var _ when name.Equals("B450M BAZOOKA (MS-7A38)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_BAZOOKA;
            case var _ when name.Equals("B450M BAZOOKA MAX WIFI (MS-7C87)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_BAZOOKA_MAX_WIFI;
            case var _ when name.Equals("B450M BAZOOKA PLUS (MS-7B90)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_BAZOOKA_PLUS;
            case var _ when name.Equals("B450M BAZOOKA V2 (MS-7A38)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_BAZOOKA_V2;
            case var _ when name.Equals("B450M GAMING PLUS (MS-7B87)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_GAMING_PLUS;
            case var _ when name.Equals("B450M MORTAR (MS-7B89)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_MORTAR;
            case var _ when name.Equals("B450M MORTAR MAX (MS-7B89)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_MORTAR_MAX;
            case var _ when name.Equals("B450M MORTAR TITANIUM (MS-7B89)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_MORTAR_TITANIUM;
            case var _ when name.Equals("B450M PRO-M2 (MS-7B84)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_PRO_M2;
            case var _ when name.Equals("B450M PRO-M2 MAX (MS-7B84)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_PRO_M2_MAX;
            case var _ when name.Equals("B450M PRO-M2 V2 (MS-7B84)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_PRO_M2_V2;
            case var _ when name.Equals("B450M PRO-VDH (MS-7A38)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_PRO_VDH;
            case var _ when name.Equals("B450M PRO-VDH MAX (MS-7A38)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_PRO_VDH_MAX;
            case var _ when name.Equals("B450M PRO-VDH PLUS (MS-7A38)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_PRO_VDH_PLUS;
            case var _ when name.Equals("B450M PRO-VDH V2 (MS-7A38)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_PRO_VDH_V2;
            case var _ when name.Equals("B450M THUNDER (MS-7B84)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_THUNDER;
            case var _ when name.Equals("B450M-X (MS-7C52)", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_X;
            case var _ when name.Equals("B450-A PRO MAX (MS-7B86)", StringComparison.OrdinalIgnoreCase):
                return Model.B450_A_PRO_MAX;
            case var _ when name.Equals("B450 GAMING PLUS (MS-7B86)", StringComparison.OrdinalIgnoreCase):
                return Model.B450_GAMING_PLUS;
            case var _ when name.Equals("B450 GAMING PLUS MAX (MS-7B86)", StringComparison.OrdinalIgnoreCase):
                return Model.B450_GAMING_PLUS_MAX;
            case var _ when name.Equals("B450 GAMING PRO CARBON AC (MS-7B85)", StringComparison.OrdinalIgnoreCase):
                return Model.B450_GAMING_PRO_CARBON_AC;
            case var _ when name.Equals("B450 GAMING PRO CARBON MAX WIFI (MS-7B85)", StringComparison.OrdinalIgnoreCase):
                return Model.B450_GAMING_PRO_CARBON_MAX_WIFI;
            case var _ when name.Equals("B450 TOMAHAWK (MS-7C02)", StringComparison.OrdinalIgnoreCase):
                return Model.B450_TOMAHAWK;
            case var _ when name.Equals("B450 TOMAHAWK MAX (MS-7C02)", StringComparison.OrdinalIgnoreCase):
                return Model.B450_TOMAHAWK_MAX;
            case var _ when name.Equals("B450 TOMAHAWK MAX II (MS-7C02)", StringComparison.OrdinalIgnoreCase):
                return Model.B450_TOMAHAWK_MAX_II;
            case var _ when name.Equals("B550 GAMING GEN3 (MS-7B86)", StringComparison.OrdinalIgnoreCase):
                return Model.B550_GAMING_GEN3;
            case var _ when name.Equals("Creator TRX40 (MS-7C59)", StringComparison.OrdinalIgnoreCase):
                return Model.CREATOR_TRX40;
            case var _ when name.Equals("MAG X570S TOMAHAWK MAX WIFI (MS-7D54)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_X570S_TOMAHAWK_MAX_WIFI;
            case var _ when name.Equals("MAG X570S TORPEDO MAX (MS-7D54)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_X570S_TORPEDO_MAX;
            case var _ when name.Equals("MAG X570 TOMAHAWK WIFI (MS-7C84)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_X570_TOMAHAWK_WIFI;
            case var _ when name.Equals("MEG X399 CREATION (MS-7B92)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_X399_CREATION;
            case var _ when name.Equals("MEG X570 GODLIKE (MS-7C34)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_X570_GODLIKE;
            case var _ when name.Equals("MPG X570 GAMING EDGE WIFI (MS-7C37)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_X570_GAMING_EDGE_WIFI;
            case var _ when name.Equals("MPG X570 GAMING PRO CARBON WIFI (MS-7B93)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_X570_GAMING_PRO_CARBON_WIFI;
            case var _ when name.Equals("PRESTIGE X570 CREATION (MS-7C36)", StringComparison.OrdinalIgnoreCase):
                return Model.PRESTIGE_X570_CREATION;
            case var _ when name.Equals("PRO B550M-P GEN3 (MS-7D95)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B550M_P_GEN3;
            case var _ when name.Equals("TRX40-A PRO (MS-7C60)", StringComparison.OrdinalIgnoreCase):
                return Model.TRX40_A_PRO;
            case var _ when name.Equals("TRX40 PRO 10G (MS-7C60)", StringComparison.OrdinalIgnoreCase):
                return Model.TRX40_PRO_10G;
            case var _ when name.Equals("TRX40 PRO WIFI (MS-7C60)", StringComparison.OrdinalIgnoreCase):
                return Model.TRX40_PRO_WIFI;
            case var _ when name.Equals("X370 GAMING M7 ACK (MS-7A35)", StringComparison.OrdinalIgnoreCase):
                return Model.X370_GAMING_M7_ACK;
            case var _ when name.Equals("X370 GAMING PLUS (MS-7A33)", StringComparison.OrdinalIgnoreCase):
                return Model.X370_GAMING_PLUS;
            case var _ when name.Equals("X370 GAMING PRO (MS-7A33)", StringComparison.OrdinalIgnoreCase):
                return Model.X370_GAMING_PRO;
            case var _ when name.Equals("X370 GAMING PRO CARBON (MS-7A32)", StringComparison.OrdinalIgnoreCase):
                return Model.X370_GAMING_PRO_CARBON;
            case var _ when name.Equals("X370 GAMING PRO CARBON AC (MS-7A32)", StringComparison.OrdinalIgnoreCase):
                return Model.X370_GAMING_PRO_CARBON_AC;
            case var _ when name.Equals("X370 KRAIT GAMING (MS-7A33)", StringComparison.OrdinalIgnoreCase):
                return Model.X370_KRAIT_GAMING;
            case var _ when name.Equals("X370 SLI PLUS (MS-7A33)", StringComparison.OrdinalIgnoreCase):
                return Model.X370_SLI_PLUS;
            case var _ when name.Equals("X370 XPOWER GAMING TITANIUM (MS-7A31)", StringComparison.OrdinalIgnoreCase):
                return Model.X370_XPOWER_GAMING_TITANIUM;
            case var _ when name.Equals("X399 GAMING PRO CARBON AC (MS-7B09)", StringComparison.OrdinalIgnoreCase):
                return Model.X399_GAMING_PRO_CARBON_AC;
            case var _ when name.Equals("X399 SLI PLUS (MS-7B09)", StringComparison.OrdinalIgnoreCase):
                return Model.X399_SLI_PLUS;
            case var _ when name.Equals("X470 GAMING M7 AC (MS-7B77)", StringComparison.OrdinalIgnoreCase):
                return Model.X470_GAMING_M7_AC;
            case var _ when name.Equals("X470 GAMING PLUS (MS-7B79)", StringComparison.OrdinalIgnoreCase):
                return Model.X470_GAMING_PLUS;
            case var _ when name.Equals("X470 GAMING PLUS MAX (MS-7B79)", StringComparison.OrdinalIgnoreCase):
                return Model.X470_GAMING_PLUS_MAX;
            case var _ when name.Equals("X470 GAMING PRO (MS-7B79)", StringComparison.OrdinalIgnoreCase):
                return Model.X470_GAMING_PRO;
            case var _ when name.Equals("X470 GAMING PRO CARBON (MS-7B78)", StringComparison.OrdinalIgnoreCase):
                return Model.X470_GAMING_PRO_CARBON;
            case var _ when name.Equals("X470 GAMING PRO CARBON AC (MS-7B78)", StringComparison.OrdinalIgnoreCase):
                return Model.X470_GAMING_PRO_CARBON_AC;
            case var _ when name.Equals("X470 GAMING PRO MAX (MS-7B79)", StringComparison.OrdinalIgnoreCase):
                return Model.X470_GAMING_PRO_MAX;
            case var _ when name.Equals("X570-A PRO (MS-7C37)", StringComparison.OrdinalIgnoreCase):
                return Model.X570_A_PRO;
            case var _ when name.Equals("B860M GAMING PLUS WIFI (MS-7E42)", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_GAMING_PLUS_WIFI;
            case var _ when name.Equals("B860M GAMING WIFI (MS-7E68)", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_GAMING_WIFI;
            case var _ when name.Equals("B860 GAMING PLUS WIFI (MS-7E41)", StringComparison.OrdinalIgnoreCase):
                return Model.B860_GAMING_PLUS_WIFI;
            case var _ when name.Equals("H810M GAMING WIFI6E (MS-7E64)", StringComparison.OrdinalIgnoreCase):
                return Model.H810M_GAMING_WIFI6E;
            case var _ when name.Equals("MAG B860M MORTAR (MS-7E40)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B860M_MORTAR;
            case var _ when name.Equals("MAG B860M MORTAR WIFI (MS-7E40)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B860M_MORTAR_WIFI;
            case var _ when name.Equals("MAG B860 TOMAHAWK WIFI (MS-7E39)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B860_TOMAHAWK_WIFI;
            case var _ when name.Equals("MEG Z890 GODLIKE (MS-7E21)", StringComparison.OrdinalIgnoreCase):
                return Model.MEG_Z890_GODLIKE;
            case var _ when name.Equals("MPG B860I EDGE TI WIFI (MS-7E43)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_B860I_EDGE_TI_WIFI;
            case var _ when name.Equals("MPG Z890 CARBON WIFI II(MS-7E17)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_Z890_CARBON_WIFI_II;
            case var _ when name.Equals("PRO B860M-A WIFI (MS-7E42)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860M_A_WIFI;
            case var _ when name.Equals("PRO B860M-B (MS-7E45)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860M_B;
            case var _ when name.Equals("PRO B860M-B WIFI (MS-7E45)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860M_B_WIFI;
            case var _ when name.Equals("PRO B860M-C EX (MS-7E35)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860M_C_EX;
            case var _ when name.Equals("PRO B860M-VC WIFI (MS-7E42)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860M_VC_WIFI;
            case var _ when name.Equals("PRO B860M-VC WIFI6E (MS-7E42)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860M_VC_WIFI6E;
            case var _ when name.Equals("PRO B860M-VC WIFI6E II (MS-7E42)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860M_VC_WIFI6E_II;
            case var _ when name.Equals("PRO B860M-X (MS-7E68)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860M_X;
            case var _ when name.Equals("PRO B860M-X WIFI (MS-7E68)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860M_X_WIFI;
            case var _ when name.Equals("PRO B860-P (MS-7E41)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860_P;
            case var _ when name.Equals("PRO B860-P WIFI (MS-7E41)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860_P_WIFI;
            case var _ when name.Equals("PRO B860-P WIFI II (MS-7E41)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860_P_WIFI_II;
            case var _ when name.Equals("PRO B860-VC WIFI (MS-7E41)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860_VC_WIFI;
            case var _ when name.Equals("PRO B860-VC WIFI6E (MS-7E41)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860_VC_WIFI6E;
            case var _ when name.Equals("PRO H810I WIFI (MS-7E65)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H810I_WIFI;
            case var _ when name.Equals("PRO H810M-B (MS-7E64)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H810M_B;
            case var _ when name.Equals("PRO H810M-B WIFI6E (MS-7E64)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H810M_B_WIFI6E;
            case var _ when name.Equals("PRO H810M-C EX (MS-7E38)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H810M_C_EX;
            case var _ when name.Equals("PRO H810M-E (MS-7E72)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H810M_E;
            case var _ when name.Equals("PRO H810M-E WIFI6E (MS-7E72)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H810M_E_WIFI6E;
            case var _ when name.Equals("PRO Z890-A WIFI6E (MS-7E32)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z890_A_WIFI6E;
            case var _ when name.Equals("PRO Z890-P (MS-7E34)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z890_P;
            case var _ when name.Equals("PRO Z890-S WIFI WHITE (MS-7E54)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z890_S_WIFI_WHITE;
            case var _ when name.Equals("PRO Z890-VC WIFI6E (MS-7E54)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z890_VC_WIFI6E;
            case var _ when name.Equals("PRO Z890-VC WIFI6E W (MS-7E54)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Z890_VC_WIFI6E_W;
            case var _ when name.Equals("Z890 GAMING PLUS TOY STORY EDITION (MS-7E34)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_GAMING_PLUS_TOY_STORY_EDITION;
            case var _ when name.Equals("Z890 GAMING PLUS WIFI6E (MS-7E34)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_GAMING_PLUS_WIFI6E;
            case var _ when name.Equals("Z890 GAMING WIFI (MS-7E54)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_GAMING_WIFI;
            case var _ when name.Equals("Z890 GAMING WIFI6E (MS-7E54)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_GAMING_WIFI6E;
            case var _ when name.Equals("Z890-W WIFI (MS-7E34)", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_W_WIFI;
            case var _ when name.Equals("B650E GAMING WIFI (MS-7E97)", StringComparison.OrdinalIgnoreCase):
                return Model.B650E_GAMING_WIFI;
            case var _ when name.Equals("B840M GAMING WIFI6E (MS-7E76)", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_GAMING_WIFI6E;
            case var _ when name.Equals("B840 GAMING PLUS WIFI (MS-7E57)", StringComparison.OrdinalIgnoreCase):
                return Model.B840_GAMING_PLUS_WIFI;
            case var _ when name.Equals("B850M GAMING PRO WIFI6E (MS-7E88)", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_GAMING_PRO_WIFI6E;
            case var _ when name.Equals("B850M GAMING WIFI (MS-7E82)", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_GAMING_WIFI;
            case var _ when name.Equals("B850M GAMING WIFI6E (MS-7E87)", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_GAMING_WIFI6E;
            case var _ when name.Equals("B850 GAMING PRO WIFI6E (MS-7E89)", StringComparison.OrdinalIgnoreCase):
                return Model.B850_GAMING_PRO_WIFI6E;
            case var _ when name.Equals("MAG B850M GAMING PRO MAX WIFI (MS-7E66)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B850M_GAMING_PRO_MAX_WIFI;
            case var _ when name.Equals("MAG B850M MORTAR MAX (MS-7E92)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B850M_MORTAR_MAX;
            case var _ when name.Equals("MAG B850M MORTAR MAX WIFI (MS-7E92)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B850M_MORTAR_MAX_WIFI;
            case var _ when name.Equals("MAG B850 TOMAHAWK MAX WIFI II (MS-7E62)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_B850_TOMAHAWK_MAX_WIFI_II;
            case var _ when name.Equals("MAG X870E TOMAHAWK MAX WIFI (MS-7E59)", StringComparison.OrdinalIgnoreCase):
                return Model.MAG_X870E_TOMAHAWK_MAX_WIFI;
            case var _ when name.Equals("MPG B850M EDGE TI MAX WIFI (MS-7E92)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_B850M_EDGE_TI_MAX_WIFI;
            case var _ when name.Equals("MPG X870E CARBON MAX PTT EDITION (MS-7E49)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_X870E_CARBON_MAX_PTT_EDITION;
            case var _ when name.Equals("MPG X870E CARBON MAX WIFI (MS-7E49)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_X870E_CARBON_MAX_WIFI;
            case var _ when name.Equals("MPG X870I EDGE TI EVO WIFI (MS-7E50)", StringComparison.OrdinalIgnoreCase):
                return Model.MPG_X870I_EDGE_TI_EVO_WIFI;
            case var _ when name.Equals("PRO B840M-B (MS-7E76)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B840M_B;
            case var _ when name.Equals("PRO B840M-B WIFI6E (MS-7E76)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B840M_B_WIFI6E;
            case var _ when name.Equals("PRO B840-VC WIFI (MS-7E57)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B840_VC_WIFI;
            case var _ when name.Equals("PRO B850M-A (MS-7E66)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B850M_A;
            case var _ when name.Equals("PRO B850M-P (MS-7E71)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B850M_P;
            case var _ when name.Equals("PRO B850M-VC WIFI6E (MS-7E71)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B850M_VC_WIFI6E;
            case var _ when name.Equals("PRO B850-VC WIFI (MS-7E56)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B850_VC_WIFI;
            case var _ when name.Equals("PRO B850-VC WIFI6E (MS-7E56)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B850_VC_WIFI6E;
            case var _ when name.Equals("PRO X870E-S EVO WIFI (MS-7E86)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_X870E_S_EVO_WIFI;
            case var _ when name.Equals("PRO X870E-X EVO (MS-7E86)", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_X870E_X_EVO;
            case var _ when name.Equals("B850M Steel Legend WiFi", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_STEEL_LEGEND_WIFI;
            case var _ when name.Equals("X870E Taichi", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("X870E Taichi Lite", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_TAICHI;
            case var _ when name.Equals("X870E Nova WiFi", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_NOVA_WIFI;
            case var _ when name.Equals("B850I Lightning WiFi", StringComparison.OrdinalIgnoreCase):
                return Model.B850I_LIGHTNING_WIFI;
            case var _ when name.StartsWith("B650M-HDV/M.2", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_HDV_M_2;
            case var _ when name.Equals("X670 AORUS ELITE AX", StringComparison.OrdinalIgnoreCase):
                return Model.X670_AORUS_ELITE_AX;
            case var _ when name.Equals("B150-HD3 DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150_HD3_DDR3;
            case var _ when name.Equals("B150-HD3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150_HD3;
            case var _ when name.Equals("B150-HD3P-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150_HD3P;
            case var _ when name.Equals("B150M-D2V DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_D2V_DDR3;
            case var _ when name.Equals("B150M-D2V-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_D2V;
            case var _ when name.Equals("B150M-D2VX-SI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_D2VX_SI;
            case var _ when name.Equals("B150M-D3H DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_D3H_DDR3;
            case var _ when name.Equals("B150M-D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_D3H;
            case var _ when name.Equals("B150M-D3V DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_D3V_DDR3;
            case var _ when name.Equals("B150M-D3V-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_D3V;
            case var _ when name.Equals("B150M-DS3H DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_DS3H_DDR3;
            case var _ when name.Equals("B150M-DS3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_DS3H;
            case var _ when name.Equals("B150M-DS3P-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_DS3P;
            case var _ when name.Equals("B150M-Gaming 3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_GAMING_3;
            case var _ when name.Equals("B150M-Gaming-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_GAMING;
            case var _ when name.Equals("B150M-HD3 DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_HD3_DDR3;
            case var _ when name.Equals("B150M-HD3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_HD3;
            case var _ when name.Equals("B150N Phoenix-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150N_PHOENIX;
            case var _ when name.Equals("B150N Phoenix-WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150N_PHOENIX_WIFI;
            case var _ when name.Equals("B150N-GSM-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B150N_GSM;
            case var _ when name.Equals("G1.SNIPER B7-CF", StringComparison.OrdinalIgnoreCase):
                return Model.G1_SNIPER_B7;
            case var _ when name.Equals("G1.SNIPER M7-CF", StringComparison.OrdinalIgnoreCase):
                return Model.G1_SNIPER_M7;
            case var _ when name.Equals("G1.Sniper Z170-CF", StringComparison.OrdinalIgnoreCase):
                return Model.G1_SNIPER_Z170;
            case var _ when name.Equals("GA-H110M-DS2-CF", StringComparison.OrdinalIgnoreCase):
                return Model.GA_H110M_DS2;
            case var _ when name.Equals("GA-H110M-H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.GA_H110M_H;
            case var _ when name.Equals("H110-D3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110_D3;
            case var _ when name.Equals("H110-D3A-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110_D3A;
            case var _ when name.Equals("H110M-A-CF", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("H110M-A", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_A;
            case var _ when name.Equals("H110M-D3H R2-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_D3H_R2;
            case var _ when name.Equals("H110M-D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_D3H;
            case var _ when name.Equals("H110M-DS2 DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_DS2_DDR3;
            case var _ when name.Equals("H110M-DS2-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_DS2;
            case var _ when name.Equals("H110M-DS2V DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_DS2V_DDR3;
            case var _ when name.Equals("H110M-DS2V-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_DS2V;
            case var _ when name.Equals("H110M-Gaming3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_GAMING3;
            case var _ when name.Equals("H110M-H DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_H_DDR3;
            case var _ when name.Equals("H110M-H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_H;
            case var _ when name.Equals("H110M-HD2-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_HD2;
            case var _ when name.Equals("H110M-HD3 DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_HD3_DDR3;
            case var _ when name.Equals("H110M-M2-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_M2;
            case var _ when name.Equals("H110M-S2 DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_S2_DDR3;
            case var _ when name.Equals("H110M-S2-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_S2;
            case var _ when name.Equals("H110M-S2H DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_S2H_DDR3;
            case var _ when name.Equals("H110M-S2H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_S2H;
            case var _ when name.Equals("H110M-S2HP-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_S2HP;
            case var _ when name.Equals("H110M-S2PH", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("H110M-S2PH-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_S2PH;
            case var _ when name.Equals("H110M-S2PH DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_S2PH_DDR3;
            case var _ when name.Equals("H110M-S2PT-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_S2PT;
            case var _ when name.Equals("H110M-S2PV DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_S2PV_DDR3;
            case var _ when name.Equals("H110M-S2PV-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_S2PV;
            case var _ when name.Equals("H110M-S2V DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_S2V_DDR3;
            case var _ when name.Equals("H110M-S2V-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_S2V;
            case var _ when name.Equals("H110M-WW-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_WW;
            case var _ when name.Equals("H110MSTX-HD3", StringComparison.OrdinalIgnoreCase):
                return Model.H110MSTX_HD3;
            case var _ when name.Equals("H110N-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110N;
            case var _ when name.Equals("H110TN-E", StringComparison.OrdinalIgnoreCase):
                return Model.H110TN_E;
            case var _ when name.Equals("H110TN-M-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H110TN_M;
            case var _ when name.Equals("H170-D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H170_D3H;
            case var _ when name.Equals("H170-D3HP-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H170_D3HP;
            case var _ when name.Equals("H170-Designare-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H170_DESIGNARE;
            case var _ when name.Equals("H170-Gaming 3", StringComparison.OrdinalIgnoreCase):
                return Model.H170_GAMING_3;
            case var _ when name.Equals("H170-HD3 DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H170_HD3_DDR3;
            case var _ when name.Equals("H170-HD3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H170_HD3;
            case var _ when name.Equals("H170M-D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H170M_D3H;
            case var _ when name.Equals("H170M-D3H-GSM-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H170M_D3H_GSM;
            case var _ when name.Equals("H170M-DS3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H170M_DS3H;
            case var _ when name.Equals("H170M-HD3 DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H170M_HD3_DDR3;
            case var _ when name.Equals("H170N-WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H170N_WIFI;
            case var _ when name.Equals("P110-D3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.P110_D3;
            case var _ when name.Equals("Q170M-MK", StringComparison.OrdinalIgnoreCase):
                return Model.Q170M_MK;
            case var _ when name.Equals("X150-PLUS WS-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X150_PLUS_WS;
            case var _ when name.Equals("X150-PRO ECC-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X150_PRO_ECC;
            case var _ when name.Equals("X150M-PLUS WS-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X150M_PLUS_WS;
            case var _ when name.Equals("X150M-PRO ECC-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X150M_PRO_ECC;
            case var _ when name.Equals("X170-Extreme ECC", StringComparison.OrdinalIgnoreCase):
                return Model.X170_EXTREME_ECC;
            case var _ when name.Equals("Z170-D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_D3H;
            case var _ when name.Equals("Z170-Gaming K3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_GAMING_K3;
            case var _ when name.Equals("Z170-HD3 DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_HD3_DDR3;
            case var _ when name.Equals("Z170-HD3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_HD3;
            case var _ when name.Equals("Z170-HD3P-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_HD3P;
            case var _ when name.Equals("Z170M-D3H DDR3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170M_D3H_DDR3;
            case var _ when name.Equals("Z170M-D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170M_D3H;
            case var _ when name.Equals("Z170M-HERO-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170M_HERO;
            case var _ when name.Equals("Z170MX-Gaming 5", StringComparison.OrdinalIgnoreCase):
                return Model.Z170MX_GAMING_5;
            case var _ when name.Equals("Z170N-Gaming 5", StringComparison.OrdinalIgnoreCase):
                return Model.Z170N_GAMING_5;
            case var _ when name.Equals("Z170X-Designare-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170X_DESIGNARE;
            case var _ when name.Equals("Z170X-Gaming 3", StringComparison.OrdinalIgnoreCase):
                return Model.Z170X_GAMING_3;
            case var _ when name.Equals("Z170X-Gaming 5", StringComparison.OrdinalIgnoreCase):
                return Model.Z170X_GAMING_5;
            case var _ when name.Equals("Z170X-Gaming 6", StringComparison.OrdinalIgnoreCase):
                return Model.Z170X_GAMING_6;
            case var _ when name.Equals("Z170X-Gaming 7", StringComparison.OrdinalIgnoreCase):
                return Model.Z170X_GAMING_7;
            case var _ when name.Equals("Z170X-Gaming GT", StringComparison.OrdinalIgnoreCase):
                return Model.Z170X_GAMING_GT;
            case var _ when name.Equals("Z170X-GamingG1", StringComparison.OrdinalIgnoreCase):
                return Model.Z170X_GAMINGG1;
            case var _ when name.Equals("Z170X-SOC Force-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170X_SOC_FORCE;
            case var _ when name.Equals("Z170X-UD3 Ultra-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170X_UD3_ULTRA;
            case var _ when name.Equals("Z170X-UD3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170X_UD3;
            case var _ when name.Equals("Z170X-UD5 TH-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170X_UD5_TH;
            case var _ when name.Equals("Z170X-UD5-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170X_UD5;
            case var _ when name.Equals("Z170X-Ultra Gaming-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170X_ULTRA_GAMING;
            case var _ when name.Equals("Z170XP-SLI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z170XP_SLI;
            case var _ when name.Equals("B250-D3A-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B250_D3A;
            case var _ when name.Equals("B250-FinTech-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B250_FINTECH;
            case var _ when name.Equals("B250-HD3P-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B250_HD3P;
            case var _ when name.Equals("B250M-D2V-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_D2V;
            case var _ when name.Equals("B250M-D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_D3H;
            case var _ when name.Equals("B250M-D3V-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_D3V;
            case var _ when name.Equals("B250M-DASH", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_DASH;
            case var _ when name.Equals("B250M-DS3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_DS3H;
            case var _ when name.Equals("B250M-Gaming5-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_GAMING5;
            case var _ when name.Equals("B250M-Gaming 3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_GAMING_3;
            case var _ when name.Equals("B250M-HD3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_HD3;
            case var _ when name.Equals("B250N Phoenix WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B250N_PHOENIX_WIFI;
            case var _ when name.Equals("B360 AORUS GAMING 3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B360_AORUS_GAMING_3;
            case var _ when name.Equals("B360 M AORUS PRO-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B360_M_AORUS_PRO;
            case var _ when name.Equals("B360HD3", StringComparison.OrdinalIgnoreCase):
                return Model.B360HD3;
            case var _ when name.Equals("B360HD3P-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B360HD3P;
            case var _ when name.Equals("B360M D2V", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_D2V;
            case var _ when name.Equals("B360M D3H GSM-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_D3H_GSM;
            case var _ when name.Equals("B360M D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_D3H;
            case var _ when name.Equals("B360M D3V", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_D3V;
            case var _ when name.Equals("B360M DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_DS3H;
            case var _ when name.Equals("B360M GAMING HD", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_GAMING_HD;
            case var _ when name.Equals("B360M HD3", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_HD3;
            case var _ when name.Equals("B360M-D3P-WG-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_D3P_WG;
            case var _ when name.Equals("B360N AORUS GAMING WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B360N_AORUS_GAMING_WIFI;
            case var _ when name.Equals("B360N GSM-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B360N_GSM;
            case var _ when name.Equals("B360N WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B360N_WIFI;
            case var _ when name.Equals("B365 HD3", StringComparison.OrdinalIgnoreCase):
                return Model.B365_HD3;
            case var _ when name.Equals("B365 M AORUS ELITE-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B365_M_AORUS_ELITE;
            case var _ when name.Equals("B365M D2V", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_D2V;
            case var _ when name.Equals("B365M D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_D3H;
            case var _ when name.Equals("B365M D3V", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_D3V;
            case var _ when name.Equals("B365M DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_DS3H;
            case var _ when name.Equals("B365M DS3H WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_DS3H_WIFI;
            case var _ when name.Equals("B365M GAMING HD", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_GAMING_HD;
            case var _ when name.Equals("B365M H", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_H;
            case var _ when name.Equals("B365M HD3", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_HD3;
            case var _ when name.Equals("B365M POWER", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_POWER;
            case var _ when name.Equals("C246-WU4-CF", StringComparison.OrdinalIgnoreCase):
                return Model.C246_WU4;
            case var _ when name.Equals("C246M-WU4-CF", StringComparison.OrdinalIgnoreCase):
                return Model.C246M_WU4;
            case var _ when name.Equals("GA-H310TN", StringComparison.OrdinalIgnoreCase):
                return Model.GA_H310TN;
            case var _ when name.Equals("GA-H310TN-R2", StringComparison.OrdinalIgnoreCase):
                return Model.GA_H310TN_R2;
            case var _ when name.Equals("GA-IMB310N", StringComparison.OrdinalIgnoreCase):
                return Model.GA_IMB310N;
            case var _ when name.Equals("GA-IMB310TN", StringComparison.OrdinalIgnoreCase):
                return Model.GA_IMB310TN;
            case var _ when name.Equals("GA-IMB310TN-M", StringComparison.OrdinalIgnoreCase):
                return Model.GA_IMB310TN_M;
            case var _ when name.Equals("GA-IMB370TN", StringComparison.OrdinalIgnoreCase):
                return Model.GA_IMB370TN;
            case var _ when name.Equals("Gaming B8-CF", StringComparison.OrdinalIgnoreCase):
                return Model.GAMING_B8;
            case var _ when name.Equals("H270-Gaming 3", StringComparison.OrdinalIgnoreCase):
                return Model.H270_GAMING_3;
            case var _ when name.Equals("H270-HD3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H270_HD3;
            case var _ when name.Equals("H270-HD3P-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H270_HD3P;
            case var _ when name.Equals("H270M-D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H270M_D3H;
            case var _ when name.Equals("H270M-DS3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H270M_DS3H;
            case var _ when name.Equals("H270M-Gaming3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H270M_GAMING3;
            case var _ when name.Equals("H270N-WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H270N_WIFI;
            case var _ when name.Equals("H310 D3", StringComparison.OrdinalIgnoreCase):
                return Model.H310_D3;
            case var _ when name.Equals("H310 D3 2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H310_D3_2_0;
            case var _ when name.Equals("H310M A 2.0-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_A_2_0;
            case var _ when name.Equals("H310M A-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_A;
            case var _ when name.Equals("H310M D2VX SI 2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_D2VX_SI_2_0;
            case var _ when name.Equals("H310M D3H", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_D3H;
            case var _ when name.Equals("H310M D3H 2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_D3H_2_0;
            case var _ when name.Equals("H310M DS2", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_DS2;
            case var _ when name.Equals("H310M DS2 2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_DS2_2_0;
            case var _ when name.Equals("H310M DS2V", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_DS2V;
            case var _ when name.Equals("H310M DS2V 2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_DS2V_2_0;
            case var _ when name.Equals("H310M DS2V DDR3", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_DS2V_DDR3;
            case var _ when name.Equals("H310M H", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_H;
            case var _ when name.Equals("H310M H 2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_H_2_0;
            case var _ when name.Equals("H310M HD2", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_HD2;
            case var _ when name.Equals("H310M HD2 2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_HD2_2_0;
            case var _ when name.Equals("H310M HD3 2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_HD3_2_0;
            case var _ when name.Equals("H310M M.2 2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_M_2_2_0;
            case var _ when name.Equals("H310M S2", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_S2;
            case var _ when name.Equals("H310M S2 2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_S2_2_0;
            case var _ when name.Equals("H310M S2H", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_S2H;
            case var _ when name.Equals("H310M S2H 2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_S2H_2_0;
            case var _ when name.Equals("H310M S2H GSM", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_S2H_GSM;
            case var _ when name.Equals("H310M S2P", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_S2P;
            case var _ when name.Equals("H310M S2V", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_S2V;
            case var _ when name.Equals("H310MSTX-HD3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H310MSTX_HD3;
            case var _ when name.Equals("H310N", StringComparison.OrdinalIgnoreCase):
                return Model.H310N;
            case var _ when name.Equals("H310N 2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H310N_2_0;
            case var _ when name.Equals("H370 AORUS GAMING 3 WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H370_AORUS_GAMING_3_WIFI;
            case var _ when name.Equals("H370 AORUS GAMING 3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H370_AORUS_GAMING_3;
            case var _ when name.Equals("H370 HD3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H370_HD3;
            case var _ when name.Equals("H370M D3H GSM-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H370M_D3H_GSM;
            case var _ when name.Equals("H370M D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H370M_D3H;
            case var _ when name.Equals("H370M DS3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H370M_DS3H;
            case var _ when name.Equals("H370N WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.H370N_WIFI;
            case var _ when name.Equals("P310 D3", StringComparison.OrdinalIgnoreCase):
                return Model.P310_D3;
            case var _ when name.Equals("Q270M-D3H", StringComparison.OrdinalIgnoreCase):
                return Model.Q270M_D3H;
            case var _ when name.Equals("Q370M D3H GSM PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.Q370M_D3H_GSM_PLUS;
            case var _ when name.Equals("Z270-Gaming 3", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_GAMING_3;
            case var _ when name.Equals("Z270-Gaming K3", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_GAMING_K3;
            case var _ when name.Equals("Z270-HD3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_HD3;
            case var _ when name.Equals("Z270-HD3P-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_HD3P;
            case var _ when name.Equals("Z270-Phoenix Gaming-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_PHOENIX_GAMING;
            case var _ when name.Equals("Z270M-D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z270M_D3H;
            case var _ when name.Equals("Z270M-D3P-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z270M_D3P;
            case var _ when name.Equals("Z270MX-Gaming5", StringComparison.OrdinalIgnoreCase):
                return Model.Z270MX_GAMING5;
            case var _ when name.Equals("Z270N-Gaming 5", StringComparison.OrdinalIgnoreCase):
                return Model.Z270N_GAMING_5;
            case var _ when name.Equals("Z270N-WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z270N_WIFI;
            case var _ when name.Equals("Z270P-D3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z270P_D3;
            case var _ when name.Equals("Z270X-DESIGNARE-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z270X_DESIGNARE;
            case var _ when name.Equals("Z270X-Gaming 5", StringComparison.OrdinalIgnoreCase):
                return Model.Z270X_GAMING_5;
            case var _ when name.Equals("Z270X-Gaming 7", StringComparison.OrdinalIgnoreCase):
                return Model.Z270X_GAMING_7;
            case var _ when name.Equals("Z270X-Gaming 8", StringComparison.OrdinalIgnoreCase):
                return Model.Z270X_GAMING_8;
            case var _ when name.Equals("Z270X-Gaming 9", StringComparison.OrdinalIgnoreCase):
                return Model.Z270X_GAMING_9;
            case var _ when name.Equals("Z270X-Gaming K5", StringComparison.OrdinalIgnoreCase):
                return Model.Z270X_GAMING_K5;
            case var _ when name.Equals("Z270X-Gaming K7", StringComparison.OrdinalIgnoreCase):
                return Model.Z270X_GAMING_K7;
            case var _ when name.Equals("Z270X-Gaming SOC-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z270X_GAMING_SOC;
            case var _ when name.Equals("Z270X-UD3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z270X_UD3;
            case var _ when name.Equals("Z270X-UD5-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z270X_UD5;
            case var _ when name.Equals("Z270X-Ultra Gaming-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z270X_ULTRA_GAMING;
            case var _ when name.Equals("Z270XP-SLI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z270XP_SLI;
            case var _ when name.Equals("Z370 AORUS Gaming 3", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_AORUS_GAMING_3;
            case var _ when name.Equals("Z370 AORUS Gaming 5-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_AORUS_GAMING_5;
            case var _ when name.Equals("Z370 AORUS Gaming 7", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_AORUS_GAMING_7;
            case var _ when name.Equals("Z370 AORUS Gaming 7-OP", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_AORUS_GAMING_7_OP;
            case var _ when name.Equals("Z370 AORUS Gaming K3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_AORUS_GAMING_K3;
            case var _ when name.Equals("Z370 AORUS Gaming WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_AORUS_GAMING_WIFI;
            case var _ when name.Equals("Z370 AORUS ULTRA GAMING 2.0-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_AORUS_ULTRA_GAMING_2_0;
            case var _ when name.Equals("Z370 AORUS ULTRA GAMING 2.0-OP-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_AORUS_ULTRA_GAMING_2_0_OP;
            case var _ when name.Equals("Z370 AORUS ULTRA GAMING WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_AORUS_ULTRA_GAMING_WIFI;
            case var _ when name.Equals("Z370 AORUS ULTRAGAMING WIFI-OP-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_AORUS_ULTRAGAMING_WIFI_OP;
            case var _ when name.Equals("Z370 AORUS Ultra Gaming-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_AORUS_ULTRA_GAMING;
            case var _ when name.Equals("Z370 HD3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_HD3;
            case var _ when name.Equals("Z370 HD3-OP-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_HD3_OP;
            case var _ when name.Equals("Z370 HD3P-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_HD3P;
            case var _ when name.Equals("Z370 UD3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_UD3H;
            case var _ when name.Equals("Z370M AORUS Gaming-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370M_AORUS_GAMING;
            case var _ when name.Equals("Z370M D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370M_D3H;
            case var _ when name.Equals("Z370M DS3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370M_DS3H;
            case var _ when name.Equals("Z370N WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370N_WIFI;
            case var _ when name.Equals("Z370XP SLI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z370XP_SLI;
            case var _ when name.Equals("Z390 AORUS ELITE-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_AORUS_ELITE;
            case var _ when name.Equals("Z390 AORUS MASTER-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_AORUS_MASTER;
            case var _ when name.Equals("Z390 AORUS PRO WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_AORUS_PRO_WIFI;
            case var _ when name.Equals("Z390 AORUS XTREME WATERFORCE5G-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_AORUS_XTREME_WATERFORCE5G;
            case var _ when name.Equals("Z390 AORUS XTREME WATERFORCE-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_AORUS_XTREME_WATERFORCE;
            case var _ when name.Equals("Z390 AORUS XTREME-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_AORUS_XTREME;
            case var _ when name.Equals("Z390 D", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_D;
            case var _ when name.Equals("Z390 DESIGNARE-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_DESIGNARE;
            case var _ when name.Equals("Z390 GAMING SLI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_GAMING_SLI;
            case var _ when name.Equals("Z390 GAMING X-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_GAMING_X;
            case var _ when name.Equals("Z390 I AORUS PRO WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_I_AORUS_PRO_WIFI;
            case var _ when name.Equals("Z390 M-CF", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_M;
            case var _ when name.Equals("Z390 UD V2", StringComparison.OrdinalIgnoreCase):
                return Model.Z390_UD_V2;
            case var _ when name.Equals("B460 AORUS PRO AC", StringComparison.OrdinalIgnoreCase):
                return Model.B460_AORUS_PRO_AC;
            case var _ when name.Equals("B460 HD3", StringComparison.OrdinalIgnoreCase):
                return Model.B460_HD3;
            case var _ when name.Equals("B460M AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_AORUS_ELITE;
            case var _ when name.Equals("B460M AORUS PRO", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_AORUS_PRO;
            case var _ when name.Equals("B460M D2V", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_D2V;
            case var _ when name.Equals("B460M D3H", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_D3H;
            case var _ when name.Equals("B460M DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_DS3H;
            case var _ when name.Equals("B460M DS3H AC", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_DS3H_AC;
            case var _ when name.Equals("B460M DS3H AC V2-Y1", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_DS3H_AC_V2_Y1;
            case var _ when name.Equals("B460M DS3H V2", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_DS3H_V2;
            case var _ when name.Equals("B460M GAMING HD", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_GAMING_HD;
            case var _ when name.Equals("B460M H", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_H;
            case var _ when name.Equals("B460M POWER", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_POWER;
            case var _ when name.Equals("B560 AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.B560_AORUS_PRO_AX;
            case var _ when name.Equals("B560 DS3H AC-Y1", StringComparison.OrdinalIgnoreCase):
                return Model.B560_DS3H_AC_Y1;
            case var _ when name.Equals("B560 HD3", StringComparison.OrdinalIgnoreCase):
                return Model.B560_HD3;
            case var _ when name.Equals("B560M D2V", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_D2V;
            case var _ when name.Equals("B560M D2VX SI", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_D2VX_SI;
            case var _ when name.Equals("B560M D3H", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_D3H;
            case var _ when name.Equals("B560M DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_DS3H;
            case var _ when name.Equals("B560M DS3H AC", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_DS3H_AC;
            case var _ when name.Equals("B560M DS3H PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_DS3H_PLUS;
            case var _ when name.Equals("B560M DS3H V2", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_DS3H_V2;
            case var _ when name.Equals("B560M DS3H V3", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_DS3H_V3;
            case var _ when name.Equals("B560M GAMING HD", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_GAMING_HD;
            case var _ when name.Equals("B560M H", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_H;
            case var _ when name.Equals("B560M H V2", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_H_V2;
            case var _ when name.Equals("B560M POWER", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_POWER;
            case var _ when name.Equals("GA-B560M-D3P", StringComparison.OrdinalIgnoreCase):
                return Model.GA_B560M_D3P;
            case var _ when name.Equals("H410M DS2V", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_DS2V;
            case var _ when name.Equals("H410M DS2V V2", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_DS2V_V2;
            case var _ when name.Equals("H410M DS2V V3", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_DS2V_V3;
            case var _ when name.Equals("H410M H", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_H;
            case var _ when name.Equals("H410M H V2", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_H_V2;
            case var _ when name.Equals("H410M H V3", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_H_V3;
            case var _ when name.Equals("H410M HD3P", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_HD3P;
            case var _ when name.Equals("H410M K", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_K;
            case var _ when name.Equals("H410M K 2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_K_2_0;
            case var _ when name.Equals("H410M S2", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_S2;
            case var _ when name.Equals("H410M S2 V2", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_S2_V2;
            case var _ when name.Equals("H410M S2 V3", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_S2_V3;
            case var _ when name.Equals("H410M S2H", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_S2H;
            case var _ when name.Equals("H410M S2H V2", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_S2H_V2;
            case var _ when name.Equals("H410M S2H V3", StringComparison.OrdinalIgnoreCase):
                return Model.H410M_S2H_V3;
            case var _ when name.Equals("H470 AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.H470_AORUS_PRO_AX;
            case var _ when name.Equals("H470 HD3", StringComparison.OrdinalIgnoreCase):
                return Model.H470_HD3;
            case var _ when name.Equals("H470I AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.H470I_AORUS_PRO_AX;
            case var _ when name.Equals("H470M DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.H470M_DS3H;
            case var _ when name.Equals("H470M H", StringComparison.OrdinalIgnoreCase):
                return Model.H470M_H;
            case var _ when name.Equals("H470M K", StringComparison.OrdinalIgnoreCase):
                return Model.H470M_K;
            case var _ when name.Equals("H510M A", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_A;
            case var _ when name.Equals("H510M DS2", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_DS2;
            case var _ when name.Equals("H510M DS2V", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_DS2V;
            case var _ when name.Equals("H510M H", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_H;
            case var _ when name.Equals("H510M H V2", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_H_V2;
            case var _ when name.Equals("H510M HD3P", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_HD3P;
            case var _ when name.Equals("H510M K", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_K;
            case var _ when name.Equals("H510M K V2", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_K_V2;
            case var _ when name.Equals("H510M S2", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_S2;
            case var _ when name.Equals("H510M S2 V2", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_S2_V2;
            case var _ when name.Equals("H510M S2H", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_S2H;
            case var _ when name.Equals("H510M S2H V2", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_S2H_V2;
            case var _ when name.Equals("H510M S2H V3", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_S2H_V3;
            case var _ when name.Equals("H510M S2P", StringComparison.OrdinalIgnoreCase):
                return Model.H510M_S2P;
            case var _ when name.Equals("Q570M D3H", StringComparison.OrdinalIgnoreCase):
                return Model.Q570M_D3H;
            case var _ when name.Equals("W480 VISION D", StringComparison.OrdinalIgnoreCase):
                return Model.W480_VISION_D;
            case var _ when name.Equals("W480 VISION W", StringComparison.OrdinalIgnoreCase):
                return Model.W480_VISION_W;
            case var _ when name.Equals("W480M VISION W", StringComparison.OrdinalIgnoreCase):
                return Model.W480M_VISION_W;
            case var _ when name.Equals("Z490 AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_AORUS_ELITE;
            case var _ when name.Equals("Z490 AORUS ELITE AC", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_AORUS_ELITE_AC;
            case var _ when name.Equals("Z490 AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_AORUS_MASTER;
            case var _ when name.Equals("Z490 AORUS MASTER WF", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_AORUS_MASTER_WF;
            case var _ when name.Equals("Z490 AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_AORUS_PRO_AX;
            case var _ when name.Equals("Z490 AORUS ULTRA", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_AORUS_ULTRA;
            case var _ when name.Equals("Z490 AORUS ULTRA-GU", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_AORUS_ULTRA_GU;
            case var _ when name.Equals("Z490 AORUS XTREME", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_AORUS_XTREME;
            case var _ when name.Equals("Z490 AORUS XTREME WF", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_AORUS_XTREME_WF;
            case var _ when name.Equals("Z490 GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_GAMING_X;
            case var _ when name.Equals("Z490 GAMING X AX", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_GAMING_X_AX;
            case var _ when name.Equals("Z490 UD", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_UD;
            case var _ when name.Equals("Z490 UD AC", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_UD_AC;
            case var _ when name.Equals("Z490 UD AC-Y1", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_UD_AC_Y1;
            case var _ when name.Equals("Z490 VISION D", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_VISION_D;
            case var _ when name.Equals("Z490 VISION G", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_VISION_G;
            case var _ when name.Equals("Z490I AORUS ULTRA", StringComparison.OrdinalIgnoreCase):
                return Model.Z490I_AORUS_ULTRA;
            case var _ when name.Equals("Z490M", StringComparison.OrdinalIgnoreCase):
                return Model.Z490M;
            case var _ when name.Equals("Z490M GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.Z490M_GAMING_X;
            case var _ when name.Equals("Z590 AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_AORUS_ELITE;
            case var _ when name.Equals("Z590 AORUS ELITE AX", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_AORUS_ELITE_AX;
            case var _ when name.Equals("Z590 AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_AORUS_MASTER;
            case var _ when name.Equals("Z590 AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_AORUS_PRO_AX;
            case var _ when name.Equals("Z590 AORUS TACHYON", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_AORUS_TACHYON;
            case var _ when name.Equals("Z590 AORUS ULTRA", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_AORUS_ULTRA;
            case var _ when name.Equals("Z590 AORUS XTREME", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_AORUS_XTREME;
            case var _ when name.Equals("Z590 D", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_D;
            case var _ when name.Equals("Z590 GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_GAMING_X;
            case var _ when name.Equals("Z590 UD", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_UD;
            case var _ when name.Equals("Z590 UD AC", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_UD_AC;
            case var _ when name.Equals("Z590 VISION D", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_VISION_D;
            case var _ when name.Equals("Z590 VISION G", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_VISION_G;
            case var _ when name.Equals("Z590I AORUS ULTRA", StringComparison.OrdinalIgnoreCase):
                return Model.Z590I_AORUS_ULTRA;
            case var _ when name.Equals("Z590I VISION D", StringComparison.OrdinalIgnoreCase):
                return Model.Z590I_VISION_D;
            case var _ when name.Equals("Z590M", StringComparison.OrdinalIgnoreCase):
                return Model.Z590M;
            case var _ when name.Equals("Z590M GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.Z590M_GAMING_X;
            case var _ when name.Equals("C621 AORUS XTREME", StringComparison.OrdinalIgnoreCase):
                return Model.C621_AORUS_XTREME;
            case var _ when name.Equals("TRX40 AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.TRX40_AORUS_MASTER;
            case var _ when name.Equals("TRX40 AORUS PRO WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TRX40_AORUS_PRO_WIFI;
            case var _ when name.Equals("TRX40 AORUS XTREME", StringComparison.OrdinalIgnoreCase):
                return Model.TRX40_AORUS_XTREME;
            case var _ when name.Equals("TRX40 DESIGNARE", StringComparison.OrdinalIgnoreCase):
                return Model.TRX40_DESIGNARE;
            case var _ when name.Equals("X299 AORUS Gaming 3 Pro-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X299_AORUS_GAMING_3_PRO;
            case var _ when name.Equals("X299 AORUS Gaming 3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X299_AORUS_GAMING_3;
            case var _ when name.Equals("X299 AORUS Gaming 7", StringComparison.OrdinalIgnoreCase):
                return Model.X299_AORUS_GAMING_7;
            case var _ when name.Equals("X299 AORUS Gaming 7 Pro", StringComparison.OrdinalIgnoreCase):
                return Model.X299_AORUS_GAMING_7_PRO;
            case var _ when name.Equals("X299 AORUS Gaming 9", StringComparison.OrdinalIgnoreCase):
                return Model.X299_AORUS_GAMING_9;
            case var _ when name.Equals("X299 AORUS Gaming-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X299_AORUS_GAMING;
            case var _ when name.Equals("X299 AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.X299_AORUS_MASTER;
            case var _ when name.Equals("X299 AORUS Ultra Gaming Pro-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X299_AORUS_ULTRA_GAMING_PRO;
            case var _ when name.Equals("X299 AORUS Ultra Gaming-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X299_AORUS_ULTRA_GAMING;
            case var _ when name.Equals("X299 DESIGNARE EX-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X299_DESIGNARE_EX;
            case var _ when name.Equals("X299 UD4 Pro-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X299_UD4_PRO;
            case var _ when name.Equals("X299 UD4-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X299_UD4;
            case var _ when name.Equals("X299X AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.X299X_AORUS_MASTER;
            case var _ when name.Equals("B660 AORUS ELITE AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660_AORUS_ELITE_AX_DDR4;
            case var _ when name.Equals("B660 AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.B660_AORUS_MASTER;
            case var _ when name.Equals("B660 AORUS MASTER DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660_AORUS_MASTER_DDR4;
            case var _ when name.Equals("B660 DS3H AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660_DS3H_AX_DDR4;
            case var _ when name.Equals("B660 GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.B660_GAMING_X;
            case var _ when name.Equals("B660 GAMING X AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660_GAMING_X_AX_DDR4;
            case var _ when name.Equals("B660 GAMING X DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660_GAMING_X_DDR4;
            case var _ when name.Equals("B660I AORUS PRO DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660I_AORUS_PRO_DDR4;
            case var _ when name.Equals("B660M AORUS ELITE AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_AORUS_ELITE_AX_DDR4;
            case var _ when name.Equals("B660M AORUS ELITE DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_AORUS_ELITE_DDR4;
            case var _ when name.Equals("B660M AORUS PRO", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_AORUS_PRO;
            case var _ when name.Equals("B660M AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_AORUS_PRO_AX;
            case var _ when name.Equals("B660M AORUS PRO AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_AORUS_PRO_AX_DDR4;
            case var _ when name.Equals("B660M AORUS PRO DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_AORUS_PRO_DDR4;
            case var _ when name.Equals("B660M D2H DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_D2H_DDR4;
            case var _ when name.Equals("B660M D2HX SI DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_D2HX_SI_DDR4;
            case var _ when name.Equals("B660M D3H DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_D3H_DDR4;
            case var _ when name.Equals("B660M DS3H DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_DS3H_DDR4;
            case var _ when name.Equals("B660M GAMING AC", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_GAMING_AC;
            case var _ when name.Equals("B660M GAMING AC DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_GAMING_AC_DDR4;
            case var _ when name.Equals("B660M GAMING DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_GAMING_DDR4;
            case var _ when name.Equals("B660M GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_GAMING_X;
            case var _ when name.Equals("B660M GAMING X AX", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_GAMING_X_AX;
            case var _ when name.Equals("B660M GAMING X AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_GAMING_X_AX_DDR4;
            case var _ when name.Equals("B660M GAMING X DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_GAMING_X_DDR4;
            case var _ when name.Equals("B660M HD3", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_HD3;
            case var _ when name.Equals("B660M HD3P", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_HD3P;
            case var _ when name.Equals("B660M K DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_K_DDR4;
            case var _ when name.Equals("B660M POWER DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_POWER_DDR4;
            case var _ when name.Equals("B760 AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.B760_AORUS_ELITE;
            case var _ when name.Equals("B760 AORUS ELITE AX", StringComparison.OrdinalIgnoreCase):
                return Model.B760_AORUS_ELITE_AX;
            case var _ when name.Equals("B760 AORUS ELITE AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760_AORUS_ELITE_AX_DDR4;
            case var _ when name.Equals("B760 AORUS ELITE DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760_AORUS_ELITE_DDR4;
            case var _ when name.Equals("B760 AORUS MASTER DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760_AORUS_MASTER_DDR4;
            case var _ when name.Equals("B760 DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.B760_DS3H;
            case var _ when name.Equals("B760 DS3H AC", StringComparison.OrdinalIgnoreCase):
                return Model.B760_DS3H_AC;
            case var _ when name.Equals("B760 DS3H AC DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760_DS3H_AC_DDR4;
            case var _ when name.Equals("B760 DS3H AX", StringComparison.OrdinalIgnoreCase):
                return Model.B760_DS3H_AX;
            case var _ when name.Equals("B760 DS3H AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760_DS3H_AX_DDR4;
            case var _ when name.Equals("B760 DS3H AX V2", StringComparison.OrdinalIgnoreCase):
                return Model.B760_DS3H_AX_V2;
            case var _ when name.Equals("B760 DS3H DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760_DS3H_DDR4;
            case var _ when name.Equals("B760 DS3H GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760_DS3H_GEN5;
            case var _ when name.Equals("B760 DS3H WIFI6E GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760_DS3H_WIFI6E_GEN5;
            case var _ when name.Equals("B760 GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.B760_GAMING_X;
            case var _ when name.Equals("B760 GAMING X AX", StringComparison.OrdinalIgnoreCase):
                return Model.B760_GAMING_X_AX;
            case var _ when name.Equals("B760 GAMING X AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760_GAMING_X_AX_DDR4;
            case var _ when name.Equals("B760 GAMING X DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760_GAMING_X_DDR4;
            case var _ when name.Equals("B760 GAMING X DDR4 GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760_GAMING_X_DDR4_GEN5;
            case var _ when name.Equals("B760 GAMING X GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760_GAMING_X_GEN5;
            case var _ when name.Equals("B760 GAMING X WIFI6E GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760_GAMING_X_WIFI6E_GEN5;
            case var _ when name.Equals("B760I AORUS PRO", StringComparison.OrdinalIgnoreCase):
                return Model.B760I_AORUS_PRO;
            case var _ when name.Equals("B760I AORUS PRO DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760I_AORUS_PRO_DDR4;
            case var _ when name.Equals("B760M AORUS ARI WIFI6E DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_ARI_WIFI6E_DDR4;
            case var _ when name.Equals("B760M AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_ELITE;
            case var _ when name.Equals("B760M AORUS ELITE AX", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_ELITE_AX;
            case var _ when name.Equals("B760M AORUS ELITE AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_ELITE_AX_DDR4;
            case var _ when name.Equals("B760M AORUS ELITE AX-P", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_ELITE_AX_P;
            case var _ when name.Equals("B760M AORUS ELITE DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_ELITE_DDR4;
            case var _ when name.Equals("B760M AORUS ELITE DDR4 GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_ELITE_DDR4_GEN5;
            case var _ when name.Equals("B760M AORUS ELITE GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_ELITE_GEN5;
            case var _ when name.Equals("B760M AORUS ELITE WIFI6E D4 GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_ELITE_WIFI6E_D4_GEN5;
            case var _ when name.Equals("B760M AORUS ELITE WIFI6E GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_ELITE_WIFI6E_GEN5;
            case var _ when name.Equals("B760M AORUS ELITE WIFI6E-P GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_ELITE_WIFI6E_P_GEN5;
            case var _ when name.Equals("B760M AORUS ELITE X AX", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_ELITE_X_AX;
            case var _ when name.Equals("B760M AORUS PRO", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_PRO;
            case var _ when name.Equals("B760M AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_PRO_AX;
            case var _ when name.Equals("B760M AORUS PRO AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_PRO_AX_DDR4;
            case var _ when name.Equals("B760M AORUS PRO DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AORUS_PRO_DDR4;
            case var _ when name.Equals("B760M C", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_C;
            case var _ when name.Equals("B760M C DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_C_DDR4;
            case var _ when name.Equals("B760M C V2", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_C_V2;
            case var _ when name.Equals("B760M C V3", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_C_V3;
            case var _ when name.Equals("B760M D", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D;
            case var _ when name.Equals("B760M D2H", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D2H;
            case var _ when name.Equals("B760M D2H DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D2H_DDR4;
            case var _ when name.Equals("B760M D2HX LITE SI", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D2HX_LITE_SI;
            case var _ when name.Equals("B760M D2HX LITE SI GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D2HX_LITE_SI_GEN5;
            case var _ when name.Equals("B760M D2HX SI", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D2HX_SI;
            case var _ when name.Equals("B760M D2HX SI DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D2HX_SI_DDR4;
            case var _ when name.Equals("B760M D2HX SI DDR4 5G", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D2HX_SI_DDR4_5G;
            case var _ when name.Equals("B760M D3H", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D3H;
            case var _ when name.Equals("B760M D3H DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D3H_DDR4;
            case var _ when name.Equals("B760M D3HP", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D3HP;
            case var _ when name.Equals("B760M D3HP DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D3HP_DDR4;
            case var _ when name.Equals("B760M D3HP WIFI6", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D3HP_WIFI6;
            case var _ when name.Equals("B760M D3HX SI", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D3HX_SI;
            case var _ when name.Equals("B760M D3HX SI GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D3HX_SI_GEN5;
            case var _ when name.Equals("B760M D3HX SI V2", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D3HX_SI_V2;
            case var _ when name.Equals("B760M D DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_D_DDR4;
            case var _ when name.Equals("B760M DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_DS3H;
            case var _ when name.Equals("B760M DS3H AX", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_DS3H_AX;
            case var _ when name.Equals("B760M DS3H AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_DS3H_AX_DDR4;
            case var _ when name.Equals("B760M DS3H DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_DS3H_DDR4;
            case var _ when name.Equals("B760M DS3H DDR4 GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_DS3H_DDR4_GEN5;
            case var _ when name.Equals("B760M DS3H GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_DS3H_GEN5;
            case var _ when name.Equals("B760M DS3H WIFI6E DDR4 GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_DS3H_WIFI6E_DDR4_GEN5;
            case var _ when name.Equals("B760M DS3H WIFI6E GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_DS3H_WIFI6E_GEN5;
            case var _ when name.Equals("B760M E", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_E;
            case var _ when name.Equals("B760M G AX", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_G_AX;
            case var _ when name.Equals("B760M GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING;
            case var _ when name.Equals("B760M GAMING AC", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_AC;
            case var _ when name.Equals("B760M GAMING AC DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_AC_DDR4;
            case var _ when name.Equals("B760M GAMING AC DDR4 GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_AC_DDR4_GEN5;
            case var _ when name.Equals("B760M GAMING DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_DDR4;
            case var _ when name.Equals("B760M GAMING PLUS WIFI DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_PLUS_WIFI_DDR4;
            case var _ when name.Equals("B760M GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_WIFI;
            case var _ when name.Equals("B760M GAMING WIFI6 PLUS GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_WIFI6_PLUS_GEN5;
            case var _ when name.Equals("B760M GAMING WIFI6E DDR4 GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_WIFI6E_DDR4_GEN5;
            case var _ when name.Equals("B760M GAMING WIFI6E GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_WIFI6E_GEN5;
            case var _ when name.Equals("B760M GAMING WIFI PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_WIFI_PLUS;
            case var _ when name.Equals("B760M GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_X;
            case var _ when name.Equals("B760M GAMING X AX", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_X_AX;
            case var _ when name.Equals("B760M GAMING X AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_X_AX_DDR4;
            case var _ when name.Equals("B760M GAMING X DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_X_DDR4;
            case var _ when name.Equals("B760M GAMING X DDR4 GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_X_DDR4_GEN5;
            case var _ when name.Equals("B760M GAMING X GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_X_GEN5;
            case var _ when name.Equals("B760M GAMING X WIFI6E DDR4 GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_X_WIFI6E_DDR4_GEN5;
            case var _ when name.Equals("B760M GAMING X WIFI6E GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_GAMING_X_WIFI6E_GEN5;
            case var _ when name.Equals("B760M H", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_H;
            case var _ when name.Equals("B760M H DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_H_DDR4;
            case var _ when name.Equals("B760M H V2", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_H_V2;
            case var _ when name.Equals("B760M K DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_K_DDR4;
            case var _ when name.Equals("B760M K V2 DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_K_V2_DDR4;
            case var _ when name.Equals("B760M POWER", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_POWER;
            case var _ when name.Equals("B760M POWER DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_POWER_DDR4;
            case var _ when name.Equals("B760M YT PIONEER WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_YT_PIONEER_WIFI;
            case var _ when name.Equals("B760M YT PIONEER WIFI PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_YT_PIONEER_WIFI_PLUS;
            case var _ when name.Equals("H610I", StringComparison.OrdinalIgnoreCase):
                return Model.H610I;
            case var _ when name.Equals("H610I DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610I_DDR4;
            case var _ when name.Equals("H610M D2VX SI DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_D2VX_SI_DDR4;
            case var _ when name.Equals("H610M D2VX SI V2 DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_D2VX_SI_V2_DDR4;
            case var _ when name.Equals("H610M D3H DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_D3H_DDR4;
            case var _ when name.Equals("H610M D3H WIFI DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_D3H_WIFI_DDR4;
            case var _ when name.Equals("H610M D3W", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_D3W;
            case var _ when name.Equals("H610M D3W DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_D3W_DDR4;
            case var _ when name.Equals("H610M D3W WIFI6", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_D3W_WIFI6;
            case var _ when name.Equals("H610M GAMING WIFI DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_GAMING_WIFI_DDR4;
            case var _ when name.Equals("H610M H", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_H;
            case var _ when name.Equals("H610M H DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_H_DDR4;
            case var _ when name.Equals("H610M H GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_H_GEN5;
            case var _ when name.Equals("H610M H V2", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_H_V2;
            case var _ when name.Equals("H610M H V2 DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_H_V2_DDR4;
            case var _ when name.Equals("H610M H V3 DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_H_V3_DDR4;
            case var _ when name.Equals("H610M HD3P", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_HD3P;
            case var _ when name.Equals("H610M K", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_K;
            case var _ when name.Equals("H610M K DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_K_DDR4;
            case var _ when name.Equals("H610M K DDR4 GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_K_DDR4_GEN5;
            case var _ when name.Equals("H610M K GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_K_GEN5;
            case var _ when name.Equals("H610M K V2", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_K_V2;
            case var _ when name.Equals("H610M S2", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_S2;
            case var _ when name.Equals("H610M S2 DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_S2_DDR4;
            case var _ when name.Equals("H610M S2 V2", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_S2_V2;
            case var _ when name.Equals("H610M S2 V2 DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_S2_V2_DDR4;
            case var _ when name.Equals("H610M S2 V3 DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_S2_V3_DDR4;
            case var _ when name.Equals("H610M S2H", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_S2H;
            case var _ when name.Equals("H610M S2H DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_S2H_DDR4;
            case var _ when name.Equals("H610M S2H V2", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_S2H_V2;
            case var _ when name.Equals("H610M S2H V2 DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_S2H_V2_DDR4;
            case var _ when name.Equals("H610M S2H V3 DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_S2H_V3_DDR4;
            case var _ when name.Equals("Q670M D3H", StringComparison.OrdinalIgnoreCase):
                return Model.Q670M_D3H;
            case var _ when name.Equals("Q670M D3H DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Q670M_D3H_DDR4;
            case var _ when name.Equals("Z690 AERO D", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AERO_D;
            case var _ when name.Equals("Z690 AERO G", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AERO_G;
            case var _ when name.Equals("Z690 AERO G DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AERO_G_DDR4;
            case var _ when name.Equals("Z690 AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AORUS_ELITE;
            case var _ when name.Equals("Z690 AORUS ELITE AX", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AORUS_ELITE_AX;
            case var _ when name.Equals("Z690 AORUS ELITE AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AORUS_ELITE_AX_DDR4;
            case var _ when name.Equals("Z690 AORUS ELITE AX DDR4 V2", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AORUS_ELITE_AX_DDR4_V2;
            case var _ when name.Equals("Z690 AORUS ELITE DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AORUS_ELITE_DDR4;
            case var _ when name.Equals("Z690 AORUS ELITE DDR4 V2", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AORUS_ELITE_DDR4_V2;
            case var _ when name.Equals("Z690 AORUS ELITE STEALTH", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AORUS_ELITE_STEALTH;
            case var _ when name.Equals("Z690 AORUS PRO DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AORUS_PRO_DDR4;
            case var _ when name.Equals("Z690 AORUS TACHYON", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AORUS_TACHYON;
            case var _ when name.Equals("Z690 AORUS XTREME", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AORUS_XTREME;
            case var _ when name.Equals("Z690 AORUS XTREME WB", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_AORUS_XTREME_WB;
            case var _ when name.Equals("Z690 GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_GAMING_X;
            case var _ when name.Equals("Z690 GAMING X DDR4 V2", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_GAMING_X_DDR4_V2;
            case var _ when name.Equals("Z690 UD", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_UD;
            case var _ when name.Equals("Z690 UD AC-Y1", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_UD_AC_Y1;
            case var _ when name.Equals("Z690 UD AX", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_UD_AX;
            case var _ when name.Equals("Z690 UD AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_UD_AX_DDR4;
            case var _ when name.Equals("Z690 UD AX DDR4 V2", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_UD_AX_DDR4_V2;
            case var _ when name.Equals("Z690 UD AX V2", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_UD_AX_V2;
            case var _ when name.Equals("Z690 UD DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_UD_DDR4;
            case var _ when name.Equals("Z690 UD DDR4 V2", StringComparison.OrdinalIgnoreCase):
                return Model.Z690_UD_DDR4_V2;
            case var _ when name.Equals("Z690I A ULTRA LITE", StringComparison.OrdinalIgnoreCase):
                return Model.Z690I_A_ULTRA_LITE;
            case var _ when name.Equals("Z690I A ULTRA LITE D4", StringComparison.OrdinalIgnoreCase):
                return Model.Z690I_A_ULTRA_LITE_D4;
            case var _ when name.Equals("Z690I A ULTRA PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.Z690I_A_ULTRA_PLUS;
            case var _ when name.Equals("Z690I A ULTRA PLUS D4", StringComparison.OrdinalIgnoreCase):
                return Model.Z690I_A_ULTRA_PLUS_D4;
            case var _ when name.Equals("Z690I AORUS ULTRA", StringComparison.OrdinalIgnoreCase):
                return Model.Z690I_AORUS_ULTRA;
            case var _ when name.Equals("Z690I AORUS ULTRA DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z690I_AORUS_ULTRA_DDR4;
            case var _ when name.Equals("Z690M AORUS ELITE AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z690M_AORUS_ELITE_AX_DDR4;
            case var _ when name.Equals("Z690M AORUS ELITE DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z690M_AORUS_ELITE_DDR4;
            case var _ when name.Equals("Z690M DS3H DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z690M_DS3H_DDR4;
            case var _ when name.Equals("Z790 A PRO X WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_A_PRO_X_WIFI7;
            case var _ when name.Equals("Z790 AERO G", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AERO_G;
            case var _ when name.Equals("Z790 AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_ELITE;
            case var _ when name.Equals("Z790 AORUS ELITE AX", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_ELITE_AX;
            case var _ when name.Equals("Z790 AORUS ELITE AX DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_ELITE_AX_DDR4;
            case var _ when name.Equals("Z790 AORUS ELITE AX ICE", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_ELITE_AX_ICE;
            case var _ when name.Equals("Z790 AORUS ELITE AX-W", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_ELITE_AX_W;
            case var _ when name.Equals("Z790 AORUS ELITE DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_ELITE_DDR4;
            case var _ when name.Equals("Z790 AORUS ELITE X", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_ELITE_X;
            case var _ when name.Equals("Z790 AORUS ELITE X AX", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_ELITE_X_AX;
            case var _ when name.Equals("Z790 AORUS ELITE X WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_ELITE_X_WIFI7;
            case var _ when name.Equals("Z790 AORUS ELITE X-YM", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_ELITE_X_YM;
            case var _ when name.Equals("Z790 AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_MASTER;
            case var _ when name.Equals("Z790 AORUS MASTER X", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_MASTER_X;
            case var _ when name.Equals("Z790 AORUS TACHYON", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_TACHYON;
            case var _ when name.Equals("Z790 AORUS TACHYON X", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_TACHYON_X;
            case var _ when name.Equals("Z790 AORUS XTREME", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_XTREME;
            case var _ when name.Equals("Z790 AORUS XTREME X", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_XTREME_X;
            case var _ when name.Equals("Z790 AORUS XTREME X ICE", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AORUS_XTREME_X_ICE;
            case var _ when name.Equals("Z790 D", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_D;
            case var _ when name.Equals("Z790 D AC", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_D_AC;
            case var _ when name.Equals("Z790 D AX", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_D_AX;
            case var _ when name.Equals("Z790 D DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_D_DDR4;
            case var _ when name.Equals("Z790 D WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_D_WIFI;
            case var _ when name.Equals("Z790 EAGLE", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_EAGLE;
            case var _ when name.Equals("Z790 EAGLE AX", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_EAGLE_AX;
            case var _ when name.Equals("Z790 GAMING PLUS AX", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_GAMING_PLUS_AX;
            case var _ when name.Equals("Z790 S DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_S_DDR4;
            case var _ when name.Equals("Z790 S WIFI DDR4", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_S_WIFI_DDR4;
            case var _ when name.Equals("Z790 UD AX", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_UD_AX;
            case var _ when name.Equals("Z790 UD WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_UD_WIFI7;
            case var _ when name.Equals("Z790I AORUS ULTRA", StringComparison.OrdinalIgnoreCase):
                return Model.Z790I_AORUS_ULTRA;
            case var _ when name.Equals("Z790M AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.Z790M_AORUS_ELITE;
            case var _ when name.Equals("Z790M AORUS ELITE AX", StringComparison.OrdinalIgnoreCase):
                return Model.Z790M_AORUS_ELITE_AX;
            case var _ when name.Equals("Z790M AORUS ELITE AX ICE", StringComparison.OrdinalIgnoreCase):
                return Model.Z790M_AORUS_ELITE_AX_ICE;
            case var _ when name.Equals("B860 AORUS ELITE WIFI7 ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B860_AORUS_ELITE_WIFI7_ICE;
            case var _ when name.Equals("B860 DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.B860_DS3H;
            case var _ when name.Equals("B860 DS3H WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B860_DS3H_WIFI6E;
            case var _ when name.Equals("B860 EAGLE WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B860_EAGLE_WIFI6E;
            case var _ when name.Equals("B860 GAMING X WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B860_GAMING_X_WIFI6E;
            case var _ when name.Equals("B860I AORUS PRO ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B860I_AORUS_PRO_ICE;
            case var _ when name.Equals("B860M AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_AORUS_ELITE;
            case var _ when name.Equals("B860M AORUS ELITE WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_AORUS_ELITE_WIFI6E;
            case var _ when name.Equals("B860M AORUS ELITE WIFI6E ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_AORUS_ELITE_WIFI6E_ICE;
            case var _ when name.Equals("B860M AORUS PRO WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_AORUS_PRO_WIFI7;
            case var _ when name.Equals("B860M C", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_C;
            case var _ when name.Equals("B860M D", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_D;
            case var _ when name.Equals("B860M D2H", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_D2H;
            case var _ when name.Equals("B860M D2HX SI", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_D2HX_SI;
            case var _ when name.Equals("B860M D2HX SI 5G", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_D2HX_SI_5G;
            case var _ when name.Equals("B860M D3HP", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_D3HP;
            case var _ when name.Equals("B860M D3W", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_D3W;
            case var _ when name.Equals("B860M DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_DS3H;
            case var _ when name.Equals("B860M DS3H WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_DS3H_WIFI6E;
            case var _ when name.Equals("B860M E", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("B860M-E", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_E;
            case var _ when name.Equals("B860M E GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_E_GEN5;
            case var _ when name.Equals("B860M EAGLE", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_EAGLE;
            case var _ when name.Equals("B860M EAGLE PLUS WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_EAGLE_PLUS_WIFI6E;
            case var _ when name.Equals("B860M EAGLE V2", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_EAGLE_V2;
            case var _ when name.Equals("B860M EAGLE WIFI6", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_EAGLE_WIFI6;
            case var _ when name.Equals("B860M EAGLE WIFI6 V2", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_EAGLE_WIFI6_V2;
            case var _ when name.Equals("B860M GAMING WIFI6", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_GAMING_WIFI6;
            case var _ when name.Equals("B860M GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_GAMING_X;
            case var _ when name.Equals("B860M GAMING X WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_GAMING_X_WIFI6E;
            case var _ when name.Equals("B860M H", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_H;
            case var _ when name.Equals("B860M K", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_K;
            case var _ when name.Equals("B860M K GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_K_GEN5;
            case var _ when name.Equals("B860M POWER", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_POWER;
            case var _ when name.Equals("H810M D2HX SI GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.H810M_D2HX_SI_GEN5;
            case var _ when name.Equals("H810M GAMING WIFI6", StringComparison.OrdinalIgnoreCase):
                return Model.H810M_GAMING_WIFI6;
            case var _ when name.Equals("H810M GAMING WIFI6 GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.H810M_GAMING_WIFI6_GEN5;
            case var _ when name.Equals("H810M H", StringComparison.OrdinalIgnoreCase):
                return Model.H810M_H;
            case var _ when name.Equals("H810M H GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.H810M_H_GEN5;
            case var _ when name.Equals("H810M K", StringComparison.OrdinalIgnoreCase):
                return Model.H810M_K;
            case var _ when name.Equals("H810M K GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.H810M_K_GEN5;
            case var _ when name.Equals("H810M S2H", StringComparison.OrdinalIgnoreCase):
                return Model.H810M_S2H;
            case var _ when name.Equals("H810M S2H GEN5", StringComparison.OrdinalIgnoreCase):
                return Model.H810M_S2H_GEN5;
            case var _ when name.Equals("W880 AI TOP", StringComparison.OrdinalIgnoreCase):
                return Model.W880_AI_TOP;
            case var _ when name.Equals("Z890 AERO D", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AERO_D;
            case var _ when name.Equals("Z890 AERO G", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AERO_G;
            case var _ when name.Equals("Z890 AI TOP", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AI_TOP;
            case var _ when name.Equals("Z890 AORUS ELITE DUO X", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AORUS_ELITE_DUO_X;
            case var _ when name.Equals("Z890 AORUS ELITE WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AORUS_ELITE_WIFI7;
            case var _ when name.Equals("Z890 AORUS ELITE WIFI7 ICE", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AORUS_ELITE_WIFI7_ICE;
            case var _ when name.Equals("Z890 AORUS ELITE WIFI7 PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AORUS_ELITE_WIFI7_PLUS;
            case var _ when name.Equals("Z890 AORUS ELITE X ICE", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AORUS_ELITE_X_ICE;
            case var _ when name.Equals("Z890 AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AORUS_MASTER;
            case var _ when name.Equals("Z890 AORUS MASTER AI TOP", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AORUS_MASTER_AI_TOP;
            case var _ when name.Equals("Z890 AORUS PRO ICE", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AORUS_PRO_ICE;
            case var _ when name.Equals("Z890 AORUS TACHYON DUO X ICE", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AORUS_TACHYON_DUO_X_ICE;
            case var _ when name.Equals("Z890 AORUS TACHYON ICE", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AORUS_TACHYON_ICE;
            case var _ when name.Equals("Z890 AORUS XTREME AI TOP", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AORUS_XTREME_AI_TOP;
            case var _ when name.Equals("Z890 D PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_D_PLUS;
            case var _ when name.Equals("Z890 EAGLE", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_EAGLE;
            case var _ when name.Equals("Z890 EAGLE PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_EAGLE_PLUS;
            case var _ when name.Equals("Z890 EAGLE WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_EAGLE_WIFI7;
            case var _ when name.Equals("Z890 EAGLE WIFI7 PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_EAGLE_WIFI7_PLUS;
            case var _ when name.Equals("Z890 GAMING X WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_GAMING_X_WIFI7;
            case var _ when name.Equals("Z890 UD", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_UD;
            case var _ when name.Equals("Z890 UD WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_UD_WIFI6E;
            case var _ when name.Equals("Z890 UD WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_UD_WIFI7;
            case var _ when name.Equals("Z890I AORUS ULTRA", StringComparison.OrdinalIgnoreCase):
                return Model.Z890I_AORUS_ULTRA;
            case var _ when name.Equals("Z890M AORUS ELITE WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.Z890M_AORUS_ELITE_WIFI7;
            case var _ when name.Equals("Z890M AORUS ELITE WIFI7 ICE", StringComparison.OrdinalIgnoreCase):
                return Model.Z890M_AORUS_ELITE_WIFI7_ICE;
            case var _ when name.Equals("Z890M FORCE DUO X WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.Z890M_FORCE_DUO_X_WIFI7;
            case var _ when name.Equals("Z890M GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.Z890M_GAMING_X;
            case var _ when name.Equals("A320-DS3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.A320_DS3;
            case var _ when name.Equals("A320M HD3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_HD3;
            case var _ when name.Equals("A320M-D2P-CF", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_D2P;
            case var _ when name.Equals("A320M-H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_H;
            case var _ when name.Equals("A320M-HD2-CF", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_HD2;
            case var _ when name.Equals("A320M-S2H V2-CF", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_S2H_V2;
            case var _ when name.Equals("A320MA-M.2-CF", StringComparison.OrdinalIgnoreCase):
                return Model.A320MA_M_2;
            case var _ when name.Equals("A520 AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.A520_AORUS_ELITE;
            case var _ when name.Equals("A520I AC", StringComparison.OrdinalIgnoreCase):
                return Model.A520I_AC;
            case var _ when name.Equals("A520M AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.A520M_AORUS_ELITE;
            case var _ when name.Equals("A520M DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.A520M_DS3H;
            case var _ when name.Equals("A520M DS3H AC", StringComparison.OrdinalIgnoreCase):
                return Model.A520M_DS3H_AC;
            case var _ when name.Equals("A520M DS3H V2", StringComparison.OrdinalIgnoreCase):
                return Model.A520M_DS3H_V2;
            case var _ when name.Equals("A520M DS3H WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.A520M_DS3H_WIFI6E;
            case var _ when name.Equals("A520M H", StringComparison.OrdinalIgnoreCase):
                return Model.A520M_H;
            case var _ when name.Equals("A520M H ARGB", StringComparison.OrdinalIgnoreCase):
                return Model.A520M_H_ARGB;
            case var _ when name.Equals("A520M K", StringComparison.OrdinalIgnoreCase):
                return Model.A520M_K;
            case var _ when name.Equals("A520M K V2", StringComparison.OrdinalIgnoreCase):
                return Model.A520M_K_V2;
            case var _ when name.Equals("A520M S2H", StringComparison.OrdinalIgnoreCase):
                return Model.A520M_S2H;
            case var _ when name.Equals("A520M S2HP", StringComparison.OrdinalIgnoreCase):
                return Model.A520M_S2HP;
            case var _ when name.Equals("AB350-Gaming-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AB350_GAMING;
            case var _ when name.Equals("AB350M-D3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AB350M_D3H;
            case var _ when name.Equals("AB350M-D3V-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AB350M_D3V;
            case var _ when name.Equals("AB350M-DASH", StringComparison.OrdinalIgnoreCase):
                return Model.AB350M_DASH;
            case var _ when name.Equals("AB350M-DS2-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AB350M_DS2;
            case var _ when name.Equals("AB350M-DS3H V2-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AB350M_DS3H_V2;
            case var _ when name.Equals("AB350M-DS3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AB350M_DS3H;
            case var _ when name.Equals("AB350M-Gaming 3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AB350M_GAMING_3;
            case var _ when name.Equals("AB350M-HD3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AB350M_HD3;
            case var _ when name.Equals("AB350N-Gaming WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AB350N_GAMING_WIFI;
            case var _ when name.Equals("AX370-Gaming 3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AX370_GAMING_3;
            case var _ when name.Equals("AX370-Gaming K3", StringComparison.OrdinalIgnoreCase):
                return Model.AX370_GAMING_K3;
            case var _ when name.Equals("AX370-Gaming K5-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AX370_GAMING_K5;
            case var _ when name.Equals("AX370-Gaming-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AX370_GAMING;
            case var _ when name.Equals("AX370M-DS3H-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AX370M_DS3H;
            case var _ when name.Equals("AX370M-Gaming 3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.AX370M_GAMING_3;
            case var _ when name.Equals("B450 AORUS PRO WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B450_AORUS_PRO_WIFI;
            case var _ when name.Equals("B450M D3HP", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_D3HP;
            case var _ when name.Equals("B450M D3HP WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_D3HP_WIFI6E;
            case var _ when name.Equals("B450M DS3H V3-CF", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_DS3H_V3;
            case var _ when name.Equals("B450M H ARGB", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_H_ARGB;
            case var _ when name.Equals("B550 AORUS ELITE WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.B550_AORUS_ELITE_WIFI7;
            case var _ when name.Equals("B550 EAGLE", StringComparison.OrdinalIgnoreCase):
                return Model.B550_EAGLE;
            case var _ when name.Equals("B550 EAGLE WIFI6", StringComparison.OrdinalIgnoreCase):
                return Model.B550_EAGLE_WIFI6;
            case var _ when name.Equals("B550 UD WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B550_UD_WIFI6E;
            case var _ when name.Equals("B550 X EAGLE", StringComparison.OrdinalIgnoreCase):
                return Model.B550_X_EAGLE;
            case var _ when name.Equals("B550 X EAGLE WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B550_X_EAGLE_WIFI6E;
            case var _ when name.Equals("B550 X GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.B550_X_GAMING;
            case var _ when name.Equals("B550 X GAMING WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.B550_X_GAMING_WIFI7;
            case var _ when name.Equals("B550M AORUS ELITE AX", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_AORUS_ELITE_AX;
            case var _ when name.Equals("B550M DS3H AC R2", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_DS3H_AC_R2;
            case var _ when name.Equals("B550M DS3H R2", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_DS3H_R2;
            case var _ when name.Equals("B550M GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_GAMING_X;
            case var _ when name.Equals("B550M GAMING X WIFI6", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_GAMING_X_WIFI6;
            case var _ when name.Equals("B550M H ARGB", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_H_ARGB;
            case var _ when name.Equals("B550M K", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_K;
            case var _ when name.Equals("B550M K WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_K_WIFI6E;
            case var _ when name.Equals("B550M X AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_X_AORUS_ELITE;
            case var _ when name.Equals("B550M X AORUS ELITE WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.B550M_X_AORUS_ELITE_WIFI7;
            case var _ when name.Equals("X470 AORUS GAMING 5 WIFI-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X470_AORUS_GAMING_5_WIFI;
            case var _ when name.Equals("X470 AORUS GAMING 7 WIFI-50-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X470_AORUS_GAMING_7_WIFI_50;
            case var _ when name.Equals("X470 AORUS ULTRA GAMING-CF", StringComparison.OrdinalIgnoreCase):
                return Model.X470_AORUS_ULTRA_GAMING;
            case var _ when name.Equals("X570 AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.X570_AORUS_ELITE;
            case var _ when name.Equals("X570 AORUS ELITE WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.X570_AORUS_ELITE_WIFI;
            case var _ when name.Equals("X570 AORUS PRO WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.X570_AORUS_PRO_WIFI;
            case var _ when name.Equals("X570 AORUS XTREME", StringComparison.OrdinalIgnoreCase):
                return Model.X570_AORUS_XTREME;
            case var _ when name.Equals("X570 I AORUS PRO WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.X570_I_AORUS_PRO_WIFI;
            case var _ when name.Equals("X570 UD", StringComparison.OrdinalIgnoreCase):
                return Model.X570_UD;
            case var _ when name.Equals("X570S AERO G", StringComparison.OrdinalIgnoreCase):
                return Model.X570S_AERO_G;
            case var _ when name.Equals("X570S AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.X570S_AORUS_ELITE;
            case var _ when name.Equals("X570S AORUS ELITE AX", StringComparison.OrdinalIgnoreCase):
                return Model.X570S_AORUS_ELITE_AX;
            case var _ when name.Equals("X570S AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.X570S_AORUS_MASTER;
            case var _ when name.Equals("X570S AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.X570S_AORUS_PRO_AX;
            case var _ when name.Equals("X570S GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.X570S_GAMING_X;
            case var _ when name.Equals("X570S I AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.X570S_I_AORUS_PRO_AX;
            case var _ when name.Equals("X570S UD", StringComparison.OrdinalIgnoreCase):
                return Model.X570S_UD;
            case var _ when name.Equals("A620AM C", StringComparison.OrdinalIgnoreCase):
                return Model.A620AM_C;
            case var _ when name.Equals("A620M C-Y1", StringComparison.OrdinalIgnoreCase):
                return Model.A620M_C_Y1;
            case var _ when name.Equals("A620M DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.A620M_DS3H;
            case var _ when name.Equals("A620M GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.A620M_GAMING_X;
            case var _ when name.Equals("A620M GAMING X AX", StringComparison.OrdinalIgnoreCase):
                return Model.A620M_GAMING_X_AX;
            case var _ when name.Equals("A620M H", StringComparison.OrdinalIgnoreCase):
                return Model.A620M_H;
            case var _ when name.Equals("A620M S2H", StringComparison.OrdinalIgnoreCase):
                return Model.A620M_S2H;
            case var _ when name.Equals("B650 AERO G", StringComparison.OrdinalIgnoreCase):
                return Model.B650_AERO_G;
            case var _ when name.Equals("B650 AORUS PRO AX", StringComparison.OrdinalIgnoreCase):
                return Model.B650_AORUS_PRO_AX;
            case var _ when name.Equals("B650 EAGLE", StringComparison.OrdinalIgnoreCase):
                return Model.B650_EAGLE;
            case var _ when name.Equals("B650 GAMING X", StringComparison.OrdinalIgnoreCase):
                return Model.B650_GAMING_X;
            case var _ when name.Equals("B650 GAMING X AX V2", StringComparison.OrdinalIgnoreCase):
                return Model.B650_GAMING_X_AX_V2;
            case var _ when name.Equals("B650 GAMING X V2", StringComparison.OrdinalIgnoreCase):
                return Model.B650_GAMING_X_V2;
            case var _ when name.Equals("B650 UD AC-Y1", StringComparison.OrdinalIgnoreCase):
                return Model.B650_UD_AC_Y1;
            case var _ when name.Equals("B650 UD AX-Y1", StringComparison.OrdinalIgnoreCase):
                return Model.B650_UD_AX_Y1;
            case var _ when name.Equals("B650E AORUS ELITE X AX ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B650E_AORUS_ELITE_X_AX_ICE;
            case var _ when name.Equals("B650E AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.B650E_AORUS_MASTER;
            case var _ when name.Equals("B650E AORUS PRO X USB4", StringComparison.OrdinalIgnoreCase):
                return Model.B650E_AORUS_PRO_X_USB4;
            case var _ when name.Equals("B650E AORUS STEALTH ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B650E_AORUS_STEALTH_ICE;
            case var _ when name.Equals("B650E AORUS TACHYON", StringComparison.OrdinalIgnoreCase):
                return Model.B650E_AORUS_TACHYON;
            case var _ when name.Equals("B650E EAGLE", StringComparison.OrdinalIgnoreCase):
                return Model.B650E_EAGLE;
            case var _ when name.Equals("B650E EAGLE WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B650E_EAGLE_WIFI6E;
            case var _ when name.Equals("B650EM C", StringComparison.OrdinalIgnoreCase):
                return Model.B650EM_C;
            case var _ when name.Equals("B650EM D2HX SI", StringComparison.OrdinalIgnoreCase):
                return Model.B650EM_D2HX_SI;
            case var _ when name.Equals("B650EM DS3H WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B650EM_DS3H_WIFI6E;
            case var _ when name.Equals("B650EM FORCE WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B650EM_FORCE_WIFI6E;
            case var _ when name.Equals("B650I AORUS ULTRA", StringComparison.OrdinalIgnoreCase):
                return Model.B650I_AORUS_ULTRA;
            case var _ when name.Equals("B650M AORUS ELITE AX ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_AORUS_ELITE_AX_ICE;
            case var _ when name.Equals("B650M C V2-Y1", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_C_V2_Y1;
            case var _ when name.Equals("B650M C V3-Y1", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_C_V3_Y1;
            case var _ when name.Equals("B650M C-Y1", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_C_Y1;
            case var _ when name.Equals("B650M D2H", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_D2H;
            case var _ when name.Equals("B650M D2HP", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_D2HP;
            case var _ when name.Equals("B650M D3HP", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_D3HP;
            case var _ when name.Equals("B650M D3HP AX", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_D3HP_AX;
            case var _ when name.Equals("B650M D3HX SI", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_D3HX_SI;
            case var _ when name.Equals("B650M DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_DS3H;
            case var _ when name.Equals("B650M GAMING PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_GAMING_PLUS_WIFI;
            case var _ when name.Equals("B650M GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_GAMING_WIFI;
            case var _ when name.Equals("B650M GAMING WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_GAMING_WIFI6E;
            case var _ when name.Equals("B650M GAMING X AX", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_GAMING_X_AX;
            case var _ when name.Equals("B650M H", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_H;
            case var _ when name.Equals("B650M K", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_K;
            case var _ when name.Equals("B650M S2H", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_S2H;
            case var _ when name.Equals("B840 EAGLE WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B840_EAGLE_WIFI6E;
            case var _ when name.Equals("B840 GAMING X WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B840_GAMING_X_WIFI6E;
            case var _ when name.Equals("B840M AORUS ELITE WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_AORUS_ELITE_WIFI6E;
            case var _ when name.Equals("B840M C", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_C;
            case var _ when name.Equals("B840M D2H", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_D2H;
            case var _ when name.Equals("B840M D2HX SI", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_D2HX_SI;
            case var _ when name.Equals("B840M D2HX SI 5G", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_D2HX_SI_5G;
            case var _ when name.Equals("B840M D3HP", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_D3HP;
            case var _ when name.Equals("B840M D3HP WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_D3HP_WIFI6E;
            case var _ when name.Equals("B840M DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_DS3H;
            case var _ when name.Equals("B840M DS3H WIFI6", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_DS3H_WIFI6;
            case var _ when name.Equals("B840M EAGLE WIFI6", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_EAGLE_WIFI6;
            case var _ when name.Equals("B840M FORCE WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_FORCE_WIFI6E;
            case var _ when name.Equals("B840M GAMING PLUS WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.GIGABYTE_B840M_GAMING_PLUS_WIFI6E;
            case var _ when name.Equals("B840M GAMING X WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_GAMING_X_WIFI6E;
            case var _ when name.Equals("B840M H", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_H;
            case var _ when name.Equals("B850 AI TOP", StringComparison.OrdinalIgnoreCase):
                return Model.B850_AI_TOP;
            case var _ when name.Equals("B850 AORUS ARI", StringComparison.OrdinalIgnoreCase):
                return Model.B850_AORUS_ARI;
            case var _ when name.Equals("B850 AORUS ELITE WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.B850_AORUS_ELITE_WIFI7;
            case var _ when name.Equals("B850 AORUS ELITE WIFI7 ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B850_AORUS_ELITE_WIFI7_ICE;
            case var _ when name.Equals("B850 AORUS ELITE X3D", StringComparison.OrdinalIgnoreCase):
                return Model.B850_AORUS_ELITE_X3D;
            case var _ when name.Equals("B850 AORUS ELITE-P ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B850_AORUS_ELITE_P_ICE;
            case var _ when name.Equals("B850 AORUS STEALTH", StringComparison.OrdinalIgnoreCase):
                return Model.B850_AORUS_STEALTH;
            case var _ when name.Equals("B850 AORUS STEALTH ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B850_AORUS_STEALTH_ICE;
            case var _ when name.Equals("B850 EAGLE ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B850_EAGLE_ICE;
            case var _ when name.Equals("B850 EAGLE WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B850_EAGLE_WIFI6E;
            case var _ when name.Equals("B850 EAGLE WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.B850_EAGLE_WIFI7;
            case var _ when name.Equals("B850 EAGLE WIFI7 ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B850_EAGLE_WIFI7_ICE;
            case var _ when name.Equals("B850 GAMING WIFI6", StringComparison.OrdinalIgnoreCase):
                return Model.B850_GAMING_WIFI6;
            case var _ when name.Equals("B850 GAMING WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B850_GAMING_WIFI6E;
            case var _ when name.Equals("B850 GAMING WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.B850_GAMING_WIFI7;
            case var _ when name.Equals("B850 GAMING X WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B850_GAMING_X_WIFI6E;
            case var _ when name.Equals("B850I AORUS PRO", StringComparison.OrdinalIgnoreCase):
                return Model.B850I_AORUS_PRO;
            case var _ when name.Equals("B850M AORUS ELITE", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_AORUS_ELITE;
            case var _ when name.Equals("B850M AORUS ELITE WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_AORUS_ELITE_WIFI6E;
            case var _ when name.Equals("B850M AORUS ELITE WIFI6E ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_AORUS_ELITE_WIFI6E_ICE;
            case var _ when name.Equals("B850M AORUS ELITE WIFI7 ICE-P", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_AORUS_ELITE_WIFI7_ICE_P;
            case var _ when name.Equals("B850M AORUS PRO WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_AORUS_PRO_WIFI7;
            case var _ when name.Equals("B850M AORUS STEALTH", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_AORUS_STEALTH;
            case var _ when name.Equals("B850M AORUS STEALTH ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_AORUS_STEALTH_ICE;
            case var _ when name.Equals("B850M C", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_C;
            case var _ when name.Equals("B850M D2HX SI", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_D2HX_SI;
            case var _ when name.Equals("B850M D2HX SI 5G", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_D2HX_SI_5G;
            case var _ when name.Equals("B850M D3HP", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_D3HP;
            case var _ when name.Equals("B850M D3HX SI", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_D3HX_SI;
            case var _ when name.Equals("B850M D5HX SI 5G", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_D5HX_SI_5G;
            case var _ when name.Equals("B850M DS3H", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_DS3H;
            case var _ when name.Equals("B850M DS3H ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_DS3H_ICE;
            case var _ when name.Equals("B850M EAGLE WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_EAGLE_WIFI6E;
            case var _ when name.Equals("B850M EAGLE WIFI6E ICE", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_EAGLE_WIFI6E_ICE;
            case var _ when name.Equals("B850M EAGLE WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_EAGLE_WIFI7;
            case var _ when name.Equals("B850M FORCE", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_FORCE;
            case var _ when name.Equals("B850M FORCE V2", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_FORCE_V2;
            case var _ when name.Equals("B850M FORCE WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_FORCE_WIFI6E;
            case var _ when name.Equals("B850M FORCE WIFI6E V2", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_FORCE_WIFI6E_V2;
            case var _ when name.Equals("B850M GAMING X WIFI6E", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_GAMING_X_WIFI6E;
            case var _ when name.Equals("EAGLE 5", StringComparison.OrdinalIgnoreCase):
                return Model.EAGLE_5;
            case var _ when name.Equals("X670 GAMING X AX", StringComparison.OrdinalIgnoreCase):
                return Model.X670_GAMING_X_AX;
            case var _ when name.Equals("X670 GAMING X AX V2", StringComparison.OrdinalIgnoreCase):
                return Model.X670_GAMING_X_AX_V2;
            case var _ when name.Equals("X670E AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.X670E_AORUS_MASTER;
            case var _ when name.Equals("X670E AORUS PRO X", StringComparison.OrdinalIgnoreCase):
                return Model.X670E_AORUS_PRO_X;
            case var _ when name.Equals("X870 AORUS ELITE X3D", StringComparison.OrdinalIgnoreCase):
                return Model.X870_AORUS_ELITE_X3D;
            case var _ when name.Equals("X870 AORUS ELITE X3D ICE", StringComparison.OrdinalIgnoreCase):
                return Model.X870_AORUS_ELITE_X3D_ICE;
            case var _ when name.Equals("X870 AORUS INFINITY", StringComparison.OrdinalIgnoreCase):
                return Model.X870_AORUS_INFINITY;
            case var _ when name.Equals("X870 AORUS STEALTH", StringComparison.OrdinalIgnoreCase):
                return Model.X870_AORUS_STEALTH;
            case var _ when name.Equals("X870 AORUS STEALTH ICE", StringComparison.OrdinalIgnoreCase):
                return Model.X870_AORUS_STEALTH_ICE;
            case var _ when name.Equals("X870 AORUS TACHYON ICE", StringComparison.OrdinalIgnoreCase):
                return Model.X870_AORUS_TACHYON_ICE;
            case var _ when name.Equals("X870 EAGLE WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.X870_EAGLE_WIFI7;
            case var _ when name.Equals("X870 GAMING WIFI6", StringComparison.OrdinalIgnoreCase):
                return Model.X870_GAMING_WIFI6;
            case var _ when name.Equals("X870 GAMING WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.X870_GAMING_WIFI7;
            case var _ when name.Equals("X870 GAMING X WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.X870_GAMING_X_WIFI7;
            case var _ when name.Equals("X870E AERO X3D DARK WOOD", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AERO_X3D_DARK_WOOD;
            case var _ when name.Equals("X870E AERO X3D WOOD", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AERO_X3D_WOOD;
            case var _ when name.Equals("X870E AORUS ELITE WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AORUS_ELITE_WIFI7;
            case var _ when name.Equals("X870E AORUS ELITE WIFI7 ICE", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AORUS_ELITE_WIFI7_ICE;
            case var _ when name.Equals("X870E AORUS ELITE X3D", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AORUS_ELITE_X3D;
            case var _ when name.Equals("X870E AORUS ELITE X3D ICE", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AORUS_ELITE_X3D_ICE;
            case var _ when name.Equals("X870E AORUS MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AORUS_MASTER;
            case var _ when name.Equals("X870E AORUS MASTER X3D", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AORUS_MASTER_X3D;
            case var _ when name.Equals("X870E AORUS MASTER X3D ICE", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AORUS_MASTER_X3D_ICE;
            case var _ when name.Equals("X870E AORUS PRO X3D", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AORUS_PRO_X3D;
            case var _ when name.Equals("X870E AORUS PRO X3D ICE", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AORUS_PRO_X3D_ICE;
            case var _ when name.Equals("X870E AORUS XTREME X3D AI TOP", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_AORUS_XTREME_X3D_AI_TOP;
            case var _ when name.Equals("X870E EAGLE WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_EAGLE_WIFI7;
            case var _ when name.Equals("X870E EAGLE X3D WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.X870E_EAGLE_X3D_WIFI7;
            case var _ when name.Equals("X870I AORUS PRO ICE", StringComparison.OrdinalIgnoreCase):
                return Model.X870I_AORUS_PRO_ICE;
            case var _ when name.Equals("X870M AORUS ELITE WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.X870M_AORUS_ELITE_WIFI7;
            case var _ when name.Equals("X870M AORUS ELITE WIFI7 ICE", StringComparison.OrdinalIgnoreCase):
                return Model.X870M_AORUS_ELITE_WIFI7_ICE;
            case var _ when name.Equals("TRX50 AERO D", StringComparison.OrdinalIgnoreCase):
                return Model.TRX50_AERO_D;
            case var _ when name.Equals("TRX50 AI TOP", StringComparison.OrdinalIgnoreCase):
                return Model.TRX50_AI_TOP;
            case var _ when name.Equals("W790 AI TOP", StringComparison.OrdinalIgnoreCase):
                return Model.W790_AI_TOP;
            case var _ when name.Equals("PROART B760-CREATOR D4", StringComparison.OrdinalIgnoreCase):
                return Model.PROART_B760_CREATOR_D4;
            case var _ when name.Equals("TUF GAMING B450-PLUS II", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B450_PLUS_II;
            case var _ when name.Equals("B150I PRO GAMING/AURA", StringComparison.OrdinalIgnoreCase):
                return Model.B150I_PRO_GAMING_AURA;
            case var _ when name.Equals("B150I PRO GAMING/WIFI/AURA", StringComparison.OrdinalIgnoreCase):
                return Model.B150I_PRO_GAMING_WIFI_AURA;
            case var _ when name.Equals("B150M-A", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_A;
            case var _ when name.Equals("B150M-A D3", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_A_D3;
            case var _ when name.Equals("B150M-A/M.2", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_A_M_2;
            case var _ when name.Equals("B150M-C/BR", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_C_BR;
            case var _ when name.Equals("B150M-C D3/BR", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_C_D3_BR;
            case var _ when name.Equals("B150M-D", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_D;
            case var _ when name.Equals("B150M-D D3", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_D_D3;
            case var _ when name.Equals("B150M-ET", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_ET;
            case var _ when name.Equals("B150M-ET D3", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_ET_D3;
            case var _ when name.Equals("B150M-F PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_F_PLUS;
            case var _ when name.Equals("B150M-K", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_K;
            case var _ when name.Equals("B150M-K D3", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_K_D3;
            case var _ when name.Equals("B150M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_PLUS;
            case var _ when name.Equals("B150M-PLUS D3", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_PLUS_D3;
            case var _ when name.Equals("B150M PRO GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_PRO_GAMING;
            case var _ when name.Equals("B150M-V PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.B150M_V_PLUS;
            case var _ when name.Equals("B150-A", StringComparison.OrdinalIgnoreCase):
                return Model.B150_A;
            case var _ when name.Equals("B150-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.B150_PLUS;
            case var _ when name.Equals("B150-PLUS D3", StringComparison.OrdinalIgnoreCase):
                return Model.B150_PLUS_D3;
            case var _ when name.Equals("B150-PRO", StringComparison.OrdinalIgnoreCase):
                return Model.B150_PRO;
            case var _ when name.Equals("B150-PRO D3", StringComparison.OrdinalIgnoreCase):
                return Model.B150_PRO_D3;
            case var _ when name.Equals("B150 PRO GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.B150_PRO_GAMING;
            case var _ when name.Equals("B150 PRO GAMING/AURA", StringComparison.OrdinalIgnoreCase):
                return Model.B150_PRO_GAMING_AURA;
            case var _ when name.Equals("B150 PRO GAMING D3", StringComparison.OrdinalIgnoreCase):
                return Model.B150_PRO_GAMING_D3;
            case var _ when name.Equals("B250M-BASALT", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_BASALT;
            case var _ when name.Equals("B250M-C PRO", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_C_PRO;
            case var _ when name.Equals("B250M-DRAGON", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_DRAGON;
            case var _ when name.Equals("B250M-KYLIN", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_KYLIN;
            case var _ when name.Equals("B250M-PIXIU", StringComparison.OrdinalIgnoreCase):
                return Model.B250M_PIXIU;
            case var _ when name.Equals("B250 MINING EXPERT", StringComparison.OrdinalIgnoreCase):
                return Model.B250_MINING_EXPERT;
            case var _ when name.Equals("E3M-PLUS V5", StringComparison.OrdinalIgnoreCase):
                return Model.E3M_PLUS_V5;
            case var _ when name.Equals("E3 PRO GAMING V5", StringComparison.OrdinalIgnoreCase):
                return Model.E3_PRO_GAMING_V5;
            case var _ when name.Equals("E3-PRO V5", StringComparison.OrdinalIgnoreCase):
                return Model.E3_PRO_V5;
            case var _ when name.Equals("EX-B150M-V", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B150M_V;
            case var _ when name.Equals("EX-B150M-V3", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B150M_V3;
            case var _ when name.Equals("EX-B150M-V5", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B150M_V5;
            case var _ when name.Equals("EX-B150M-V5 D3", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B150M_V5_D3;
            case var _ when name.Equals("EX-B150-V7", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B150_V7;
            case var _ when name.Equals("EX-B250M-V3", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B250M_V3;
            case var _ when name.Equals("EX-B250-V7", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B250_V7;
            case var _ when name.Equals("EX-H110M-V", StringComparison.OrdinalIgnoreCase):
                return Model.EX_H110M_V;
            case var _ when name.Equals("EX-H110M-V3", StringComparison.OrdinalIgnoreCase):
                return Model.EX_H110M_V3;
            case var _ when name.Equals("H110I-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.H110I_PLUS;
            case var _ when name.Equals("H110I-PLUS D3", StringComparison.OrdinalIgnoreCase):
                return Model.H110I_PLUS_D3;
            case var _ when name.Equals("H110I-PLUS D3/MS", StringComparison.OrdinalIgnoreCase):
                return Model.H110I_PLUS_D3_MS;
            case var _ when name.Equals("H110M2 D3", StringComparison.OrdinalIgnoreCase):
                return Model.H110M2_D3;
            case var _ when name.Equals("H110M-A D3", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_A_D3;
            case var _ when name.Equals("H110M-A/DP", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_A_DP;
            case var _ when name.Equals("H110M-A/M.2", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_A_M_2;
            case var _ when name.Equals("H110M-C", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_C;
            case var _ when name.Equals("H110M-C2", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_C2;
            case var _ when name.Equals("H110M-CS", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_CS;
            case var _ when name.Equals("H110M-CS/BR", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_CS_BR;
            case var _ when name.Equals("H110M-C/BR", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_C_BR;
            case var _ when name.Equals("H110M-C D3", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_C_D3;
            case var _ when name.Equals("H110M-C D3/BR", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_C_D3_BR;
            case var _ when name.Equals("H110M-C/PS", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_C_PS;
            case var _ when name.Equals("H110M-D", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_D;
            case var _ when name.Equals("H110M-D D3", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_D_D3;
            case var _ when name.Equals("H110M-E", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_E;
            case var _ when name.Equals("H110M-E D3", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_E_D3;
            case var _ when name.Equals("H110M-E/M.2", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_E_M_2;
            case var _ when name.Equals("H110M-F", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_F;
            case var _ when name.Equals("H110M-K", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_K;
            case var _ when name.Equals("H110M-K D3", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_K_D3;
            case var _ when name.Equals("H110M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_PLUS;
            case var _ when name.Equals("H110M-PLUS D3", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_PLUS_D3;
            case var _ when name.Equals("H110M-R", StringComparison.OrdinalIgnoreCase):
                return Model.H110M_R;
            case var _ when name.Equals("H110S1", StringComparison.OrdinalIgnoreCase):
                return Model.H110S1;
            case var _ when name.Equals("H110S2", StringComparison.OrdinalIgnoreCase):
                return Model.H110S2;
            case var _ when name.Equals("H110T", StringComparison.OrdinalIgnoreCase):
                return Model.H110T;
            case var _ when name.Equals("H110-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.H110_PLUS;
            case var _ when name.Equals("H170I-PLUS D3", StringComparison.OrdinalIgnoreCase):
                return Model.H170I_PLUS_D3;
            case var _ when name.Equals("H170I-PRO", StringComparison.OrdinalIgnoreCase):
                return Model.H170I_PRO;
            case var _ when name.Equals("H170M-E D3", StringComparison.OrdinalIgnoreCase):
                return Model.H170M_E_D3;
            case var _ when name.Equals("H170M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.H170M_PLUS;
            case var _ when name.Equals("H170M-PLUS/BR", StringComparison.OrdinalIgnoreCase):
                return Model.H170M_PLUS_BR;
            case var _ when name.Equals("H170-PLUS D3", StringComparison.OrdinalIgnoreCase):
                return Model.H170_PLUS_D3;
            case var _ when name.Equals("H170-PRO", StringComparison.OrdinalIgnoreCase):
                return Model.H170_PRO;
            case var _ when name.Equals("H170 PRO GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.H170_PRO_GAMING;
            case var _ when name.Equals("H170-PRO/USB 3.1", StringComparison.OrdinalIgnoreCase):
                return Model.H170_PRO_USB_3_1;
            case var _ when name.Equals("MAXIMUS IX APEX", StringComparison.OrdinalIgnoreCase):
                return Model.MAXIMUS_IX_APEX;
            case var _ when name.Equals("MAXIMUS IX CODE", StringComparison.OrdinalIgnoreCase):
                return Model.MAXIMUS_IX_CODE;
            case var _ when name.Equals("MAXIMUS IX EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.MAXIMUS_IX_EXTREME;
            case var _ when name.Equals("MAXIMUS IX FORMULA", StringComparison.OrdinalIgnoreCase):
                return Model.MAXIMUS_IX_FORMULA;
            case var _ when name.Equals("MAXIMUS IX HERO", StringComparison.OrdinalIgnoreCase):
                return Model.MAXIMUS_IX_HERO;
            case var _ when name.Equals("MAXIMUS VIII EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.MAXIMUS_VIII_EXTREME;
            case var _ when name.Equals("MAXIMUS VIII FORMULA", StringComparison.OrdinalIgnoreCase):
                return Model.MAXIMUS_VIII_FORMULA;
            case var _ when name.Equals("MAXIMUS VIII GENE", StringComparison.OrdinalIgnoreCase):
                return Model.MAXIMUS_VIII_GENE;
            case var _ when name.Equals("MAXIMUS VIII HERO", StringComparison.OrdinalIgnoreCase):
                return Model.MAXIMUS_VIII_HERO;
            case var _ when name.Equals("MAXIMUS VIII HERO ALPHA", StringComparison.OrdinalIgnoreCase):
                return Model.MAXIMUS_VIII_HERO_ALPHA;
            case var _ when name.Equals("MAXIMUS VIII IMPACT", StringComparison.OrdinalIgnoreCase):
                return Model.MAXIMUS_VIII_IMPACT;
            case var _ when name.Equals("MAXIMUS VIII RANGER", StringComparison.OrdinalIgnoreCase):
                return Model.MAXIMUS_VIII_RANGER;
            case var _ when name.Equals("P10S WS", StringComparison.OrdinalIgnoreCase):
                return Model.P10S_WS;
            case var _ when name.Equals("PRIME B250M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B250M_A;
            case var _ when name.Equals("PRIME B250M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B250M_C;
            case var _ when name.Equals("PRIME B250M-D", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B250M_D;
            case var _ when name.Equals("PRIME B250M-J", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B250M_J;
            case var _ when name.Equals("PRIME B250M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B250M_K;
            case var _ when name.Equals("PRIME B250M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B250M_PLUS;
            case var _ when name.Equals("PRIME B250M-PLUS/BR", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B250M_PLUS_BR;
            case var _ when name.Equals("PRIME B250-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B250_A;
            case var _ when name.Equals("PRIME B250-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B250_PLUS;
            case var _ when name.Equals("PRIME B250-PRO", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B250_PRO;
            case var _ when name.Equals("PRIME H110M2", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H110M2;
            case var _ when name.Equals("PRIME H110M-P", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H110M_P;
            case var _ when name.Equals("PRIME H270M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H270M_PLUS;
            case var _ when name.Equals("PRIME H270-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H270_PLUS;
            case var _ when name.Equals("PRIME H270-PRO", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H270_PRO;
            case var _ when name.Equals("PRIME Q270M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Q270M_C;
            case var _ when name.Equals("PRIME Z270M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z270M_PLUS;
            case var _ when name.Equals("PRIME Z270M-PLUS/BR", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z270M_PLUS_BR;
            case var _ when name.Equals("PRIME Z270-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z270_A;
            case var _ when name.Equals("PRIME Z270-AR", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z270_AR;
            case var _ when name.Equals("PRIME Z270-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z270_K;
            case var _ when name.Equals("PRIME Z270-P", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z270_P;
            case var _ when name.Equals("Q170M2", StringComparison.OrdinalIgnoreCase):
                return Model.Q170M2;
            case var _ when name.Equals("Q170M-C", StringComparison.OrdinalIgnoreCase):
                return Model.Q170M_C;
            case var _ when name.Equals("Q170M-CM-B", StringComparison.OrdinalIgnoreCase):
                return Model.Q170M_CM_B;
            case var _ when name.Equals("Q170S1", StringComparison.OrdinalIgnoreCase):
                return Model.Q170S1;
            case var _ when name.Equals("Q170T", StringComparison.OrdinalIgnoreCase):
                return Model.Q170T;
            case var _ when name.Equals("Q270M-CM-A", StringComparison.OrdinalIgnoreCase):
                return Model.Q270M_CM_A;
            case var _ when name.Equals("SABERTOOTH Z170 MARK 1", StringComparison.OrdinalIgnoreCase):
                return Model.SABERTOOTH_Z170_MARK_1;
            case var _ when name.Equals("SABERTOOTH Z170 S", StringComparison.OrdinalIgnoreCase):
                return Model.SABERTOOTH_Z170_S;
            case var _ when name.Equals("STRIX B250F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.STRIX_B250F_GAMING;
            case var _ when name.Equals("STRIX B250G GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.STRIX_B250G_GAMING;
            case var _ when name.Equals("STRIX B250H GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.STRIX_B250H_GAMING;
            case var _ when name.Equals("STRIX B250I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.STRIX_B250I_GAMING;
            case var _ when name.Equals("STRIX H270F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.STRIX_H270F_GAMING;
            case var _ when name.Equals("STRIX H270I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.STRIX_H270I_GAMING;
            case var _ when name.Equals("STRIX Z270E GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.STRIX_Z270E_GAMING;
            case var _ when name.Equals("STRIX Z270F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.STRIX_Z270F_GAMING;
            case var _ when name.Equals("STRIX Z270G GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.STRIX_Z270G_GAMING;
            case var _ when name.Equals("STRIX Z270H GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.STRIX_Z270H_GAMING;
            case var _ when name.Equals("STRIX Z270H GAMING K1", StringComparison.OrdinalIgnoreCase):
                return Model.STRIX_Z270H_GAMING_K1;
            case var _ when name.Equals("STRIX Z270I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.STRIX_Z270I_GAMING;
            case var _ when name.Equals("TROOPER B150 D3", StringComparison.OrdinalIgnoreCase):
                return Model.TROOPER_B150_D3;
            case var _ when name.Equals("TROOPER H110 D3", StringComparison.OrdinalIgnoreCase):
                return Model.TROOPER_H110_D3;
            case var _ when name.Equals("TUF Z270 MARK 1", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_Z270_MARK_1;
            case var _ when name.Equals("TUF Z270 MARK 2", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_Z270_MARK_2;
            case var _ when name.Equals("Z170I PRO GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.Z170I_PRO_GAMING;
            case var _ when name.Equals("Z170M-E D3", StringComparison.OrdinalIgnoreCase):
                return Model.Z170M_E_D3;
            case var _ when name.Equals("Z170M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.Z170M_PLUS;
            case var _ when name.Equals("Z170M-PLUS/BR", StringComparison.OrdinalIgnoreCase):
                return Model.Z170M_PLUS_BR;
            case var _ when name.Equals("Z170-AR", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_AR;
            case var _ when name.Equals("Z170-DELUXE", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_DELUXE;
            case var _ when name.Equals("Z170-E", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_E;
            case var _ when name.Equals("Z170-K", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_K;
            case var _ when name.Equals("Z170-P", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_P;
            case var _ when name.Equals("Z170-PREMIUM", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_PREMIUM;
            case var _ when name.Equals("Z170-PRO", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_PRO;
            case var _ when name.Equals("Z170 PRO GAMING/AURA", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_PRO_GAMING_AURA;
            case var _ when name.Equals("Z170-P D3", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_P_D3;
            case var _ when name.Equals("Z170-WS", StringComparison.OrdinalIgnoreCase):
                return Model.Z170_WS;
            case var _ when name.Equals("Z270-DRAGON", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_DRAGON;
            case var _ when name.Equals("Z270-WS", StringComparison.OrdinalIgnoreCase):
                return Model.Z270_WS;
            case var _ when name.Equals("B360M-BASALT", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_BASALT;
            case var _ when name.Equals("B360M-DRAGON", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_DRAGON;
            case var _ when name.Equals("B360M-DRAGON S", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_DRAGON_S;
            case var _ when name.Equals("B360M-KYLIN", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_KYLIN;
            case var _ when name.Equals("B360M-PIXIU", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_PIXIU;
            case var _ when name.Equals("B360M-PIXIU V2", StringComparison.OrdinalIgnoreCase):
                return Model.B360M_PIXIU_V2;
            case var _ when name.Equals("B365M-A/FPT", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_A_FPT;
            case var _ when name.Equals("B365M-BASALT", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_BASALT;
            case var _ when name.Equals("B365M-KYLIN", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_KYLIN;
            case var _ when name.Equals("B365M-PIXIU", StringComparison.OrdinalIgnoreCase):
                return Model.B365M_PIXIU;
            case var _ when name.Equals("CSM PRO-E1", StringComparison.OrdinalIgnoreCase):
                return Model.CSM_PRO_E1;
            case var _ when name.Equals("CSM PRO-E1 R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.CSM_PRO_E1_R2_0;
            case var _ when name.Equals("CSM PRO-E3", StringComparison.OrdinalIgnoreCase):
                return Model.CSM_PRO_E3;
            case var _ when name.Equals("CSM PRO-E3 R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.CSM_PRO_E3_R2_0;
            case var _ when name.Equals("EX-B360M-V", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B360M_V;
            case var _ when name.Equals("EX-B360M-V3", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B360M_V3;
            case var _ when name.Equals("EX-B360M-V5", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B360M_V5;
            case var _ when name.Equals("EX-B365M-V", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B365M_V;
            case var _ when name.Equals("EX-B365M-V5", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B365M_V5;
            case var _ when name.Equals("EX-H310M-V3", StringComparison.OrdinalIgnoreCase):
                return Model.EX_H310M_V3;
            case var _ when name.Equals("EX-H310M-V3 R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.EX_H310M_V3_R2_0;
            case var _ when name.Equals("H310A-EM-A", StringComparison.OrdinalIgnoreCase):
                return Model.H310A_EM_A;
            case var _ when name.Equals("H310I-IM-A R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.H310I_IM_A_R2_0;
            case var _ when name.Equals("H310M-IM-A", StringComparison.OrdinalIgnoreCase):
                return Model.H310M_IM_A;
            case var _ when name.Equals("H370 MINING MASTER", StringComparison.OrdinalIgnoreCase):
                return Model.H370_MINING_MASTER;
            case var _ when name.Equals("PRIME B360M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B360M_A;
            case var _ when name.Equals("PRIME B360M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B360M_C;
            case var _ when name.Equals("PRIME B360M-D", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B360M_D;
            case var _ when name.Equals("PRIME B360M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B360M_K;
            case var _ when name.Equals("PRIME B360-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B360_PLUS;
            case var _ when name.Equals("PRIME B365M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B365M_A;
            case var _ when name.Equals("PRIME B365M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B365M_C;
            case var _ when name.Equals("PRIME B365M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B365M_K;
            case var _ when name.Equals("PRIME B365-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B365_PLUS;
            case var _ when name.Equals("PRIME H310I-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310I_PLUS;
            case var _ when name.Equals("PRIME H310I-PLUS R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310I_PLUS_R2_0;
            case var _ when name.Equals("PRIME H310M2 R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M2_R2_0;
            case var _ when name.Equals("PRIME H310M2 R2.0/FPT II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M2_R2_0_FPT_II;
            case var _ when name.Equals("PRIME H310M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_A;
            case var _ when name.Equals("PRIME H310M-A R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_A_R2_0;
            case var _ when name.Equals("PRIME H310M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_C;
            case var _ when name.Equals("PRIME H310M-CS R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_CS_R2_0;
            case var _ when name.Equals("PRIME H310M-C/PS R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_C_PS_R2_0;
            case var _ when name.Equals("PRIME H310M-C R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_C_R2_0;
            case var _ when name.Equals("PRIME H310M-D", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_D;
            case var _ when name.Equals("PRIME H310M-DASH", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_DASH;
            case var _ when name.Equals("PRIME H310M-DASH R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_DASH_R2_0;
            case var _ when name.Equals("PRIME H310M-D R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_D_R2_0;
            case var _ when name.Equals("PRIME H310M-E", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_E;
            case var _ when name.Equals("PRIME H310M-E/BR", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_E_BR;
            case var _ when name.Equals("PRIME H310M-E R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_E_R2_0;
            case var _ when name.Equals("PRIME H310M-E R2.0/BR", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_E_R2_0_BR;
            case var _ when name.Equals("PRIME H310M-F", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_F;
            case var _ when name.Equals("PRIME H310M-F R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_F_R2_0;
            case var _ when name.Equals("PRIME H310M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_K;
            case var _ when name.Equals("PRIME H310M-K R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_K_R2_0;
            case var _ when name.Equals("PRIME H310M-R R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310M_R_R2_0;
            case var _ when name.Equals("PRIME H310T", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310T;
            case var _ when name.Equals("PRIME H310T R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310T_R2_0;
            case var _ when name.Equals("PRIME H310-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310_PLUS;
            case var _ when name.Equals("PRIME H310-PLUS R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H310_PLUS_R2_0;
            case var _ when name.Equals("PRIME H370M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H370M_PLUS;
            case var _ when name.Equals("PRIME H370-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H370_A;
            case var _ when name.Equals("PRIME H370-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H370_PLUS;
            case var _ when name.Equals("PRIME J4005I-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_J4005I_C;
            case var _ when name.Equals("PRIME J4005I-C/BR", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_J4005I_C_BR;
            case var _ when name.Equals("PRIME N4000T", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_N4000T;
            case var _ when name.Equals("PRIME Q370M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Q370M_C;
            case var _ when name.Equals("PRIME Z370M-PLUS II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z370M_PLUS_II;
            case var _ when name.Equals("PRIME Z370-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z370_A;
            case var _ when name.Equals("PRIME Z370-A II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z370_A_II;
            case var _ when name.Equals("PRIME Z370-P", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z370_P;
            case var _ when name.Equals("PRIME Z370-P II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z370_P_II;
            case var _ when name.Equals("PRIME Z390M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z390M_PLUS;
            case var _ when name.Equals("PRIME Z390-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z390_A;
            case var _ when name.Equals("PRIME Z390-A_H10", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z390_A_H10;
            case var _ when name.Equals("PRIME Z390-P", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z390_P;
            case var _ when name.Equals("PRO H310M-R R2.0 WI-FI", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H310M_R_R2_0_WIFI;
            case var _ when name.Equals("Pro WS C246-ACE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_C246_ACE;
            case var _ when name.Equals("Q370M-IM-A", StringComparison.OrdinalIgnoreCase):
                return Model.Q370M_IM_A;
            case var _ when name.Equals("ROG MAXIMUS XI APEX", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XI_APEX;
            case var _ when name.Equals("ROG MAXIMUS XI CODE", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XI_CODE;
            case var _ when name.Equals("ROG MAXIMUS XI EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XI_EXTREME;
            case var _ when name.Equals("ROG MAXIMUS XI GENE", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XI_GENE;
            case var _ when name.Equals("ROG MAXIMUS X CODE", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_X_CODE;
            case var _ when name.Equals("ROG MAXIMUS X FORMULA", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_X_FORMULA;
            case var _ when name.Equals("ROG MAXIMUS X HERO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_X_HERO;
            case var _ when name.Equals("ROG STRIX B360-F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B360_F_GAMING;
            case var _ when name.Equals("ROG STRIX B360-G GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B360_G_GAMING;
            case var _ when name.Equals("ROG STRIX B360-H GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B360_H_GAMING;
            case var _ when name.Equals("ROG STRIX B360-H GAMING/OPTANE", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B360_H_GAMING_OPTANE;
            case var _ when name.Equals("ROG STRIX B360-I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B360_I_GAMING;
            case var _ when name.Equals("ROG STRIX B365-F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B365_F_GAMING;
            case var _ when name.Equals("ROG STRIX B365-G GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B365_G_GAMING;
            case var _ when name.Equals("ROG STRIX H370-F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_H370_F_GAMING;
            case var _ when name.Equals("ROG STRIX H370-I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_H370_I_GAMING;
            case var _ when name.Equals("ROG STRIX Z370-E GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z370_E_GAMING;
            case var _ when name.Equals("ROG STRIX Z370-F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z370_F_GAMING;
            case var _ when name.Equals("ROG STRIX Z370-G GAMING (WI-FI AC)", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z370_G_GAMING_WIFI_AC;
            case var _ when name.Equals("ROG STRIX Z370-H GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z370_H_GAMING;
            case var _ when name.Equals("ROG STRIX Z370-I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z370_I_GAMING;
            case var _ when name.Equals("ROG STRIX Z390-H GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z390_H_GAMING;
            case var _ when name.Equals("TUF B360M-E GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B360M_E_GAMING;
            case var _ when name.Equals("TUF B360M-PLUS GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B360M_PLUS_GAMING;
            case var _ when name.Equals("TUF B360M-PLUS GAMING/BR", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B360M_PLUS_GAMING_BR;
            case var _ when name.Equals("TUF B360M-PLUS GAMING S", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B360M_PLUS_GAMING_S;
            case var _ when name.Equals("TUF B360-PLUS GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B360_PLUS_GAMING;
            case var _ when name.Equals("TUF B360-PLUS GAMING S", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B360_PLUS_GAMING_S;
            case var _ when name.Equals("TUF B360-PRO GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B360_PRO_GAMING;
            case var _ when name.Equals("TUF B360-PRO GAMING (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B360_PRO_GAMING_WIFI;
            case var _ when name.Equals("TUF B365M-PLUS GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B365M_PLUS_GAMING;
            case var _ when name.Equals("TUF B365-PLUS GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B365_PLUS_GAMING;
            case var _ when name.Equals("TUF H310M-PLUS GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_H310M_PLUS_GAMING;
            case var _ when name.Equals("TUF H310M-PLUS GAMING/BR", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_H310M_PLUS_GAMING_BR;
            case var _ when name.Equals("TUF H310M-PLUS GAMING R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_H310M_PLUS_GAMING_R2_0;
            case var _ when name.Equals("TUF H310-PLUS GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_H310_PLUS_GAMING;
            case var _ when name.Equals("TUF H370-PRO GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_H370_PRO_GAMING;
            case var _ when name.Equals("TUF H370-PRO GAMING (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_H370_PRO_GAMING_WIFI;
            case var _ when name.Equals("TUF Z370-PLUS GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_Z370_PLUS_GAMING;
            case var _ when name.Equals("TUF Z370-PLUS GAMING II", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_Z370_PLUS_GAMING_II;
            case var _ when name.Equals("TUF Z370-PRO GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_Z370_PRO_GAMING;
            case var _ when name.Equals("TUF Z390M-PRO GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_Z390M_PRO_GAMING;
            case var _ when name.Equals("TUF Z390M-PRO GAMING (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_Z390M_PRO_GAMING_WIFI;
            case var _ when name.Equals("TUF Z390-PLUS GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_Z390_PLUS_GAMING;
            case var _ when name.Equals("TUF Z390-PLUS GAMING (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_Z390_PLUS_GAMING_WIFI;
            case var _ when name.Equals("TUF Z390-PRO GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_Z390_PRO_GAMING;
            case var _ when name.Equals("WS C246 PRO", StringComparison.OrdinalIgnoreCase):
                return Model.WS_C246_PRO;
            case var _ when name.Equals("WS Z390 PRO", StringComparison.OrdinalIgnoreCase):
                return Model.WS_Z390_PRO;
            case var _ when name.Equals("Z370-DRAGON", StringComparison.OrdinalIgnoreCase):
                return Model.Z370_DRAGON;
            case var _ when name.Equals("B460M-BASALT", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_BASALT;
            case var _ when name.Equals("B460M-KYLIN", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_KYLIN;
            case var _ when name.Equals("B460M-N", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_N;
            case var _ when name.Equals("B460M-P", StringComparison.OrdinalIgnoreCase):
                return Model.B460M_P;
            case var _ when name.Equals("B560M-N", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_N;
            case var _ when name.Equals("B560M-P", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_P;
            case var _ when name.Equals("B560M-T", StringComparison.OrdinalIgnoreCase):
                return Model.B560M_T;
            case var _ when name.Equals("EX-B460M-V5", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B460M_V5;
            case var _ when name.Equals("EX-B560M-V5", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B560M_V5;
            case var _ when name.Equals("EX-H410M-V3", StringComparison.OrdinalIgnoreCase):
                return Model.EX_H410M_V3;
            case var _ when name.Equals("EX-H510M-V3", StringComparison.OrdinalIgnoreCase):
                return Model.EX_H510M_V3;
            case var _ when name.Equals("PRIME B460I-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B460I_PLUS;
            case var _ when name.Equals("PRIME B460M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B460M_A;
            case var _ when name.Equals("PRIME B460M-AJ", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B460M_AJ;
            case var _ when name.Equals("PRIME B460M-A R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B460M_A_R2_0;
            case var _ when name.Equals("PRIME B460M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B460M_K;
            case var _ when name.Equals("PRIME B460-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B460_PLUS;
            case var _ when name.Equals("PRIME B560M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B560M_A;
            case var _ when name.Equals("PRIME B560M-A AC", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B560M_A_AC;
            case var _ when name.Equals("PRIME B560M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B560M_K;
            case var _ when name.Equals("PRIME B560-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B560_PLUS;
            case var _ when name.Equals("PRIME B560-PLUS AC-HES", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B560_PLUS_AC_HES;
            case var _ when name.Equals("PRIME H410I-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H410I_PLUS;
            case var _ when name.Equals("PRIME H410M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H410M_A;
            case var _ when name.Equals("PRIME H410M-CS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H410M_CS;
            case var _ when name.Equals("PRIME H410M-D", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H410M_D;
            case var _ when name.Equals("PRIME H410M-E", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H410M_E;
            case var _ when name.Equals("PRIME H410M-F", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H410M_F;
            case var _ when name.Equals("PRIME H410M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H410M_K;
            case var _ when name.Equals("PRIME H410M-K R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H410M_K_R2_0;
            case var _ when name.Equals("PRIME H410M-K R3.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H410M_K_R3_0;
            case var _ when name.Equals("PRIME H410M-R", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H410M_R;
            case var _ when name.Equals("PRIME H470M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H470M_PLUS;
            case var _ when name.Equals("PRIME H470-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H470_PLUS;
            case var _ when name.Equals("PRIME H510M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510M_A;
            case var _ when name.Equals("PRIME H510M-A R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510M_A_R2_0;
            case var _ when name.Equals("PRIME H510M-A WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510M_A_WIFI;
            case var _ when name.Equals("PRIME H510M-C/PS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510M_C_PS;
            case var _ when name.Equals("PRIME H510M-D", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510M_D;
            case var _ when name.Equals("PRIME H510M-E", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510M_E;
            case var _ when name.Equals("PRIME H510M-E R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510M_E_R2_0;
            case var _ when name.Equals("PRIME H510M-F", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510M_F;
            case var _ when name.Equals("PRIME H510M-F R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510M_F_R2_0;
            case var _ when name.Equals("PRIME H510M-F R3.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510M_F_R3_0;
            case var _ when name.Equals("PRIME H510M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510M_K;
            case var _ when name.Equals("PRIME H510M-K R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510M_K_R2_0;
            case var _ when name.Equals("PRIME H510M-R", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510M_R;
            case var _ when name.Equals("PRIME H510M-R R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510M_R_R2_0;
            case var _ when name.Equals("PRIME H510T2/CSM", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H510T2_CSM;
            case var _ when name.Equals("PRIME H570M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H570M_PLUS;
            case var _ when name.Equals("PRIME H570-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H570_PLUS;
            case var _ when name.Equals("PRIME Z490M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z490M_PLUS;
            case var _ when name.Equals("PRIME Z490-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z490_A;
            case var _ when name.Equals("PRIME Z490-P", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z490_P;
            case var _ when name.Equals("PRIME Z490-V", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z490_V;
            case var _ when name.Equals("PRIME Z590M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z590M_PLUS;
            case var _ when name.Equals("PRIME Z590-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z590_A;
            case var _ when name.Equals("PRIME Z590-P", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z590_P;
            case var _ when name.Equals("PRIME Z590-P WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z590_P_WIFI;
            case var _ when name.Equals("PRIME Z590-V", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z590_V;
            case var _ when name.Equals("ProArt Z490-CREATOR 10G", StringComparison.OrdinalIgnoreCase):
                return Model.PROART_Z490_CREATOR_10G;
            case var _ when name.Equals("PRO B460M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B460M_C;
            case var _ when name.Equals("Pro B560M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B560M_C;
            case var _ when name.Equals("Pro B560M-CT", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B560M_CT;
            case var _ when name.Equals("PRO H410M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H410M_C;
            case var _ when name.Equals("PRO H410M-C2", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H410M_C2;
            case var _ when name.Equals("PRO H410T", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H410T;
            case var _ when name.Equals("Pro H510M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H510M_C;
            case var _ when name.Equals("Pro H510M-CT", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H510M_CT;
            case var _ when name.Equals("PRO Q470M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Q470M_C;
            case var _ when name.Equals("Pro Q570M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Q570M_C;
            case var _ when name.Equals("Pro WS W480-ACE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_W480_ACE;
            case var _ when name.Equals("ROG MAXIMUS XIII APEX", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XIII_APEX;
            case var _ when name.Equals("ROG MAXIMUS XIII EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XIII_EXTREME;
            case var _ when name.Equals("ROG MAXIMUS XIII EXTREME GLACIAL", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XIII_EXTREME_GLACIAL;
            case var _ when name.Equals("ROG MAXIMUS XIII HERO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XIII_HERO;
            case var _ when name.Equals("ROG MAXIMUS XII APEX", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XII_APEX;
            case var _ when name.Equals("ROG MAXIMUS XII EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XII_EXTREME;
            case var _ when name.Equals("ROG MAXIMUS XII EXTREME GUNDAM", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_XII_EXTREME_GUNDAM;
            case var _ when name.Equals("ROG STRIX B460-F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B460_F_GAMING;
            case var _ when name.Equals("ROG STRIX B460-G GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B460_G_GAMING;
            case var _ when name.Equals("ROG STRIX B460-H GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B460_H_GAMING;
            case var _ when name.Equals("ROG STRIX B460-I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B460_I_GAMING;
            case var _ when name.Equals("ROG STRIX B560-A GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B560_A_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B560-E GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B560_E_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B560-F GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B560_F_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B560-G GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B560_G_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B560-I GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B560_I_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX H470-I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_H470_I_GAMING;
            case var _ when name.Equals("ROG STRIX Z490-A GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z490_A_GAMING;
            case var _ when name.Equals("ROG STRIX Z490-E GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z490_E_GAMING;
            case var _ when name.Equals("ROG STRIX Z490-F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z490_F_GAMING;
            case var _ when name.Equals("ROG STRIX Z490-G GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z490_G_GAMING;
            case var _ when name.Equals("ROG STRIX Z490-G GAMING (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z490_G_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z490-H GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z490_H_GAMING;
            case var _ when name.Equals("ROG STRIX Z490-I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z490_I_GAMING;
            case var _ when name.Equals("ROG STRIX Z590-A GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z590_A_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z590-A GAMING WIFI II", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z590_A_GAMING_WIFI_II;
            case var _ when name.Equals("ROG STRIX Z590-E GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z590_E_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z590-F GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z590_F_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z590-I GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z590_I_GAMING_WIFI;
            case var _ when name.Equals("TUF GAMING B460M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B460M_PLUS;
            case var _ when name.Equals("TUF GAMING B460M-PLUS (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B460M_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B460M-PRO", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B460M_PRO;
            case var _ when name.Equals("TUF GAMING B460-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B460_PLUS;
            case var _ when name.Equals("TUF GAMING B460-PRO (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B460_PRO_WIFI;
            case var _ when name.Equals("TUF GAMING B560M-E", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B560M_E;
            case var _ when name.Equals("TUF GAMING B560M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B560M_PLUS;
            case var _ when name.Equals("TUF GAMING B560M-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B560M_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B560-KIMETSU NO YAIBA", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B560_KIMETSU_NO_YAIBA;
            case var _ when name.Equals("TUF GAMING B560-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B560_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING H470-PRO", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_H470_PRO;
            case var _ when name.Equals("TUF GAMING H470-PRO (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_H470_PRO_WIFI;
            case var _ when name.Equals("TUF GAMING H570-PRO", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_H570_PRO;
            case var _ when name.Equals("TUF GAMING H570-PRO WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_H570_PRO_WIFI;
            case var _ when name.Equals("TUF GAMING Z490-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z490_PLUS;
            case var _ when name.Equals("TUF GAMING Z490-PLUS (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z490_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING Z590-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z590_PLUS;
            case var _ when name.Equals("TUF GAMING Z590-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z590_PLUS_WIFI;
            case var _ when name.Equals("Z490-GUNDAM (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.Z490_GUNDAM_WIFI;
            case var _ when name.Equals("Z590 WIFI GUNDAM EDITION", StringComparison.OrdinalIgnoreCase):
                return Model.Z590_WIFI_GUNDAM_EDITION;
            case var _ when name.Equals("B660M-N D4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_N_D4;
            case var _ when name.Equals("B660M-P D4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_P_D4;
            case var _ when name.Equals("B660M-T D4", StringComparison.OrdinalIgnoreCase):
                return Model.B660M_T_D4;
            case var _ when name.Equals("B760M-AYW PRO WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AYW_PRO_WIFI;
            case var _ when name.Equals("B760M-AYW WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AYW_WIFI;
            case var _ when name.Equals("B760M-AYW WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AYW_WIFI_D4;
            case var _ when name.Equals("B760M-AYW WIFI D4 II", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AYW_WIFI_D4_II;
            case var _ when name.Equals("B760M-AYW WIFI II", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_AYW_WIFI_II;
            case var _ when name.Equals("B760M-G D4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_G_D4;
            case var _ when name.Equals("B760M MAX GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_MAX_GAMING_WIFI;
            case var _ when name.Equals("B760M-P", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_P;
            case var _ when name.Equals("B760M-P D4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_P_D4;
            case var _ when name.Equals("B760M-P D4 R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_P_D4_R2_0;
            case var _ when name.Equals("B760M-P D4 R3.0", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_P_D4_R3_0;
            case var _ when name.Equals("B760M-P R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_P_R2_0;
            case var _ when name.Equals("B760M-T", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_T;
            case var _ when name.Equals("B760M-T D4", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_T_D4;
            case var _ when name.Equals("B760M-T D4 R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_T_D4_R2_0;
            case var _ when name.Equals("B760M-T R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_T_R2_0;
            case var _ when name.Equals("B760M-YT CLIMBER", StringComparison.OrdinalIgnoreCase):
                return Model.B760M_YT_CLIMBER;
            case var _ when name.Equals("EX-B660M-V5 D4", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B660M_V5_D4;
            case var _ when name.Equals("EX-B660M-V5 PRO D4", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B660M_V5_PRO_D4;
            case var _ when name.Equals("EX-B760M-V5", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B760M_V5;
            case var _ when name.Equals("EX-B760M-V5 D4", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B760M_V5_D4;
            case var _ when name.Equals("EX-B760M-V5 PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B760M_V5_PLUS;
            case var _ when name.Equals("EX-B760M-V7", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B760M_V7;
            case var _ when name.Equals("EX-B760M-V7 II", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B760M_V7_II;
            case var _ when name.Equals("EX-H610M-V3 D4", StringComparison.OrdinalIgnoreCase):
                return Model.EX_H610M_V3_D4;
            case var _ when name.Equals("H610M-AYW D4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_AYW_D4;
            case var _ when name.Equals("H610M-G D4", StringComparison.OrdinalIgnoreCase):
                return Model.H610M_G_D4;
            case var _ when name.Equals("PRIME B660M-AJ D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B660M_AJ_D4;
            case var _ when name.Equals("PRIME B660M-A AC D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B660M_A_AC_D4;
            case var _ when name.Equals("PRIME B660M-A D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B660M_A_D4;
            case var _ when name.Equals("PRIME B660M-A WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B660M_A_WIFI_D4;
            case var _ when name.Equals("PRIME B660M-K D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B660M_K_D4;
            case var _ when name.Equals("PRIME B660-PLUS D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B660_PLUS_D4;
            case var _ when name.Equals("PRIME B760M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_A;
            case var _ when name.Equals("PRIME B760M-AJ D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_AJ_D4;
            case var _ when name.Equals("PRIME B760M-A AX", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_A_AX;
            case var _ when name.Equals("PRIME B760M-A AX6", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_A_AX6;
            case var _ when name.Equals("PRIME B760M-A AX6 II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_A_AX6_II;
            case var _ when name.Equals("PRIME B760M-A AX D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_A_AX_D4;
            case var _ when name.Equals("PRIME B760M-A D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_A_D4;
            case var _ when name.Equals("PRIME B760M-A II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_A_II;
            case var _ when name.Equals("PRIME B760M-A WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_A_WIFI;
            case var _ when name.Equals("PRIME B760M-A WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_A_WIFI_D4;
            case var _ when name.Equals("PRIME B760M-A WIFI II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_A_WIFI_II;
            case var _ when name.Equals("PRIME B760M-F", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_F;
            case var _ when name.Equals("PRIME B760M-F D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_F_D4;
            case var _ when name.Equals("PRIME B760M-F WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_F_WIFI;
            case var _ when name.Equals("PRIME B760M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_K;
            case var _ when name.Equals("PRIME B760M-K D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_K_D4;
            case var _ when name.Equals("PRIME B760M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_PLUS;
            case var _ when name.Equals("PRIME B760M-R D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760M_R_D4;
            case var _ when name.Equals("PRIME B760-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760_PLUS;
            case var _ when name.Equals("PRIME B760-PLUS D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760_PLUS_D4;
            case var _ when name.Equals("PRIME B760-PLUS TW D5", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B760_PLUS_TW_D5;
            case var _ when name.Equals("PRIME H610I-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610I_PLUS;
            case var _ when name.Equals("PRIME H610I-PLUS D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610I_PLUS_D4;
            case var _ when name.Equals("PRIME H610M2 FPT", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M2_FPT;
            case var _ when name.Equals("PRIME H610M2-TF", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M2_TF;
            case var _ when name.Equals("PRIME H610M5 FPT-CSM", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M5_FPT_CSM;
            case var _ when name.Equals("PRIME H610M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_A;
            case var _ when name.Equals("PRIME H610M-A D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_A_D4;
            case var _ when name.Equals("PRIME H610M-A WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_A_WIFI;
            case var _ when name.Equals("PRIME H610M-A WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_A_WIFI_D4;
            case var _ when name.Equals("PRIME H610M-CS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_CS;
            case var _ when name.Equals("PRIME H610M-CS 2.5G", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_CS_2_5G;
            case var _ when name.Equals("PRIME H610M-CS D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_CS_D4;
            case var _ when name.Equals("PRIME H610M-C/PS D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_C_PS_D4;
            case var _ when name.Equals("PRIME H610M-D", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_D;
            case var _ when name.Equals("PRIME H610M-D D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_D_D4;
            case var _ when name.Equals("PRIME H610M-E", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_E;
            case var _ when name.Equals("PRIME H610M-E D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_E_D4;
            case var _ when name.Equals("PRIME H610M-F", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_F;
            case var _ when name.Equals("PRIME H610M-F D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_F_D4;
            case var _ when name.Equals("PRIME H610M-F D4 R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_F_D4_R2_0;
            case var _ when name.Equals("PRIME H610M-F D4 R3.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_F_D4_R3_0;
            case var _ when name.Equals("PRIME H610M-F WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_F_WIFI;
            case var _ when name.Equals("PRIME H610M-F WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_F_WIFI_D4;
            case var _ when name.Equals("PRIME H610M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_K;
            case var _ when name.Equals("PRIME H610M-K ARGB", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_K_ARGB;
            case var _ when name.Equals("PRIME H610M-K D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_K_D4;
            case var _ when name.Equals("PRIME H610M-K D4 ARGB", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_K_D4_ARGB;
            case var _ when name.Equals("PRIME H610M-P D4-CSM", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_P_D4_CSM;
            case var _ when name.Equals("PRIME H610M-R", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_R;
            case var _ when name.Equals("PRIME H610M-R D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H610M_R_D4;
            case var _ when name.Equals("PRIME H670-PLUS D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H670_PLUS_D4;
            case var _ when name.Equals("PRIME H770-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H770_PLUS;
            case var _ when name.Equals("PRIME H770-PLUS D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H770_PLUS_D4;
            case var _ when name.Equals("PRIME N100I-D D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_N100I_D_D4;
            case var _ when name.Equals("PRIME Z690M-PLUS D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z690M_PLUS_D4;
            case var _ when name.Equals("PRIME Z690-P", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z690_P;
            case var _ when name.Equals("PRIME Z690-P D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z690_P_D4;
            case var _ when name.Equals("PRIME Z690-P WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z690_P_WIFI;
            case var _ when name.Equals("PRIME Z690-P WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z690_P_WIFI_D4;
            case var _ when name.Equals("PRIME Z790M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z790M_PLUS;
            case var _ when name.Equals("PRIME Z790M-PLUS D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z790M_PLUS_D4;
            case var _ when name.Equals("PRIME Z790-A WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z790_A_WIFI;
            case var _ when name.Equals("PRIME Z790-P", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z790_P;
            case var _ when name.Equals("PRIME Z790-P D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z790_P_D4;
            case var _ when name.Equals("PRIME Z790-P WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z790_P_WIFI;
            case var _ when name.Equals("PRIME Z790-P WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z790_P_WIFI_D4;
            case var _ when name.Equals("PRIME Z790-V AX", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z790_V_AX;
            case var _ when name.Equals("PRIME Z790-V WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z790_V_WIFI;
            case var _ when name.Equals("ProArt B660-CREATOR D4", StringComparison.OrdinalIgnoreCase):
                return Model.PROART_B660_CREATOR_D4;
            case var _ when name.Equals("ProArt B760-CREATOR", StringComparison.OrdinalIgnoreCase):
                return Model.PROART_B760_CREATOR;
            case var _ when name.Equals("ProArt B760-CREATOR WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PROART_B760_CREATOR_WIFI;
            case var _ when name.Equals("ProArt Z690-CREATOR WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PROART_Z690_CREATOR_WIFI;
            case var _ when name.Equals("ProArt Z790-CREATOR WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PROART_Z790_CREATOR_WIFI;
            case var _ when name.Equals("Pro B660M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660M_C;
            case var _ when name.Equals("Pro B660M-C2 D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660M_C2_D4;
            case var _ when name.Equals("Pro B660M-C D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B660M_C_D4;
            case var _ when name.Equals("Pro B760M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760M_C;
            case var _ when name.Equals("Pro B760M-CT", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B760M_CT;
            case var _ when name.Equals("Pro H610M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H610M_C;
            case var _ when name.Equals("Pro H610M-CT2 D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H610M_CT2_D4;
            case var _ when name.Equals("Pro H610M-CT D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H610M_CT_D4;
            case var _ when name.Equals("Pro H610M-C D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H610M_C_D4;
            case var _ when name.Equals("Pro H610T", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H610T;
            case var _ when name.Equals("Pro H610T D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H610T_D4;
            case var _ when name.Equals("Pro Q670M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Q670M_C;
            case var _ when name.Equals("Pro Q670M-CE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Q670M_CE;
            case var _ when name.Equals("Pro Q670M-CE D4", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Q670M_CE_D4;
            case var _ when name.Equals("Pro WS W680M-ACE SE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_W680M_ACE_SE;
            case var _ when name.Equals("Pro WS W680-ACE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_W680_ACE;
            case var _ when name.Equals("Pro WS W680-ACE IPMI", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_W680_ACE_IPMI;
            case var _ when name.Equals("ROG MAXIMUS Z690 APEX", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z690_APEX;
            case var _ when name.Equals("ROG MAXIMUS Z690 EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z690_EXTREME;
            case var _ when name.Equals("ROG MAXIMUS Z690 HERO EVA", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z690_HERO_EVA;
            case var _ when name.Equals("ROG MAXIMUS Z790 APEX", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z790_APEX;
            case var _ when name.Equals("ROG MAXIMUS Z790 APEX ENCORE", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z790_APEX_ENCORE;
            case var _ when name.Equals("ROG MAXIMUS Z790 EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z790_EXTREME;
            case var _ when name.Equals("ROG MAXIMUS Z790 HERO BTF", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z790_HERO_BTF;
            case var _ when name.Equals("ROG MAXIMUS Z790 HERO EVA-02", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z790_HERO_EVA_02;
            case var _ when name.Equals("ROG STRIX B660-A GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B660_A_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B660-A GAMING WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B660_A_GAMING_WIFI_D4;
            case var _ when name.Equals("ROG STRIX B660-F GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B660_F_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B660-G GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B660_G_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B660-I GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B660_I_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B760-A GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B760_A_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B760-A GAMING WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B760_A_GAMING_WIFI_D4;
            case var _ when name.Equals("ROG STRIX B760-F GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B760_F_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B760-G GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B760_G_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B760-G GAMING WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B760_G_GAMING_WIFI_D4;
            case var _ when name.Equals("ROG STRIX B760-G GAMING WIFI S", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B760_G_GAMING_WIFI_S;
            case var _ when name.Equals("ROG STRIX Z690-A GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z690_A_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z690-E GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z690_E_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z690-F GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z690_F_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z690-I GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z690_I_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z790-A GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z790_A_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z790-A GAMING WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z790_A_GAMING_WIFI_D4;
            case var _ when name.Equals("ROG STRIX Z790-A GAMING WIFI II", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z790_A_GAMING_WIFI_II;
            case var _ when name.Equals("ROG STRIX Z790-A GAMING WIFI S", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z790_A_GAMING_WIFI_S;
            case var _ when name.Equals("ROG STRIX Z790-F GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z790_F_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z790-F GAMING WIFI II", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z790_F_GAMING_WIFI_II;
            case var _ when name.Equals("ROG STRIX Z790-H GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z790_H_GAMING_WIFI;
            case var _ when name.Equals("TUF GAMING B660M-E D4", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B660M_E_D4;
            case var _ when name.Equals("TUF GAMING B660M-PLUS D4", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B660M_PLUS_D4;
            case var _ when name.Equals("TUF GAMING B660M-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B660M_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B660M-PLUS WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B660M_PLUS_WIFI_D4;
            case var _ when name.Equals("TUF GAMING B660-PLUS WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B660_PLUS_WIFI_D4;
            case var _ when name.Equals("TUF GAMING B760M-BTF WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B760M_BTF_WIFI;
            case var _ when name.Equals("TUF GAMING B760M-BTF WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B760M_BTF_WIFI_D4;
            case var _ when name.Equals("TUF GAMING B760M-E D4", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B760M_E_D4;
            case var _ when name.Equals("TUF GAMING B760M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B760M_PLUS;
            case var _ when name.Equals("TUF GAMING B760M-PLUS D4", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B760M_PLUS_D4;
            case var _ when name.Equals("TUF GAMING B760M-PLUS II", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B760M_PLUS_II;
            case var _ when name.Equals("TUF GAMING B760M-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B760M_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B760M-PLUS WIFI II", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B760M_PLUS_WIFI_II;
            case var _ when name.Equals("TUF GAMING B760-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B760_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B760-PLUS WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B760_PLUS_WIFI_D4;
            case var _ when name.Equals("TUF GAMING H670-PRO WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_H670_PRO_WIFI_D4;
            case var _ when name.Equals("TUF GAMING H770-PRO WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_H770_PRO_WIFI;
            case var _ when name.Equals("TUF GAMING Z690-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z690_PLUS;
            case var _ when name.Equals("TUF GAMING Z690-PLUS D4", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z690_PLUS_D4;
            case var _ when name.Equals("TUF GAMING Z690-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z690_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING Z690-PLUS WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z690_PLUS_WIFI_D4;
            case var _ when name.Equals("TUF GAMING Z790-BTF WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z790_BTF_WIFI;
            case var _ when name.Equals("TUF GAMING Z790-PLUS D4", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z790_PLUS_D4;
            case var _ when name.Equals("TUF GAMING Z790-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z790_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING Z790-PLUS WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z790_PLUS_WIFI_D4;
            case var _ when name.Equals("TUF GAMING Z790-PRO WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z790_PRO_WIFI;
            case var _ when name.Equals("TX GAMING B760M WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TX_GAMING_B760M_WIFI;
            case var _ when name.Equals("TX GAMING B760M WIFI D4", StringComparison.OrdinalIgnoreCase):
                return Model.TX_GAMING_B760M_WIFI_D4;
            case var _ when name.Equals("TX GAMING B760-BTF WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TX_GAMING_B760_BTF_WIFI;
            case var _ when name.Equals("Z790-AYW OC WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AYW_OC_WIFI;
            case var _ when name.Equals("Z790-AYW WIFI W", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AYW_WIFI_W;
            case var _ when name.Equals("Z790-AYW WIFI W II", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_AYW_WIFI_W_II;
            case var _ when name.Equals("Z790 GAMING WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_GAMING_WIFI7;
            case var _ when name.Equals("Z790 MAX GAMING WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.Z790_MAX_GAMING_WIFI7;
            case var _ when name.Equals("B860M AYW GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_AYW_GAMING_WIFI;
            case var _ when name.Equals("B860M-BRO", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_BRO;
            case var _ when name.Equals("B860M MAX GAMING AX", StringComparison.OrdinalIgnoreCase):
                return Model.B860M_MAX_GAMING_AX;
            case var _ when name.Equals("EX-B860M-V5", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B860M_V5;
            case var _ when name.Equals("EX-B860M-V5 PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B860M_V5_PLUS;
            case var _ when name.Equals("H810M AYW GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.H810M_AYW_GAMING_WIFI;
            case var _ when name.Equals("PRIME B860M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B860M_A;
            case var _ when name.Equals("PRIME B860M-A WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B860M_A_WIFI;
            case var _ when name.Equals("PRIME B860M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B860M_K;
            case var _ when name.Equals("PRIME B860M-N", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B860M_N;
            case var _ when name.Equals("PRIME B860-N", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B860_N;
            case var _ when name.Equals("PRIME B860-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B860_PLUS;
            case var _ when name.Equals("PRIME B860-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B860_PLUS_WIFI;
            case var _ when name.Equals("PRIME H810M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H810M_A;
            case var _ when name.Equals("PRIME H810M-A WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H810M_A_WIFI;
            case var _ when name.Equals("PRIME H810M-E", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H810M_E;
            case var _ when name.Equals("PRIME H810M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H810M_K;
            case var _ when name.Equals("PRIME H810M-X 2.5G", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_H810M_X_2_5G;
            case var _ when name.Equals("PRIME Z890M-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z890M_PLUS_WIFI;
            case var _ when name.Equals("PRIME Z890-P", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z890_P;
            case var _ when name.Equals("PRIME Z890-P WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_Z890_P_WIFI;
            case var _ when name.Equals("ProArt Z890-CREATOR WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PROART_Z890_CREATOR_WIFI;
            case var _ when name.Equals("Pro B860M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860M_C;
            case var _ when name.Equals("Pro B860M-CT", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B860M_CT;
            case var _ when name.Equals("Pro H810M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H810M_C;
            case var _ when name.Equals("Pro H810M-CT", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H810M_CT;
            case var _ when name.Equals("Pro H810M-C II", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H810M_C_II;
            case var _ when name.Equals("Pro H810T", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_H810T;
            case var _ when name.Equals("Pro Q870I-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Q870I_C;
            case var _ when name.Equals("Pro Q870M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Q870M_C;
            case var _ when name.Equals("Pro Q870M-C V2", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_Q870M_C_V2;
            case var _ when name.Equals("Pro WS W880-ACE SE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_W880_ACE_SE;
            case var _ when name.Equals("Pro WS Z890-ACE SE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_Z890_ACE_SE;
            case var _ when name.Equals("ROG MAXIMUS Z890 APEX", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z890_APEX;
            case var _ when name.Equals("ROG MAXIMUS Z890 EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z890_EXTREME;
            case var _ when name.Equals("ROG MAXIMUS Z890 HERO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z890_HERO;
            case var _ when name.Equals("ROG MAXIMUS Z890 HERO BTF", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_MAXIMUS_Z890_HERO_BTF;
            case var _ when name.Equals("ROG STRIX B860-A GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B860_A_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B860-F GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B860_F_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B860-G GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B860_G_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B860-I GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B860_I_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z890-A GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z890_A_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z890-A GAMING WIFI S", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z890_A_GAMING_WIFI_S;
            case var _ when name.Equals("ROG STRIX Z890-F GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z890_F_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z890-H GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z890_H_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX Z890-I GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_Z890_I_GAMING_WIFI;
            case var _ when name.Equals("TUF GAMING B860M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B860M_PLUS;
            case var _ when name.Equals("TUF GAMING B860M-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B860M_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B860-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B860_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING Z890-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z890_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING Z890-PRO WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_Z890_PRO_WIFI;
            case var _ when name.Equals("TX GAMING B860M WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TX_GAMING_B860M_WIFI;
            case var _ when name.Equals("Z890 AYW GAMING WIFI W", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_AYW_GAMING_WIFI_W;
            case var _ when name.Equals("Z890 MAX GAMING WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.Z890_MAX_GAMING_WIFI7;
            case var _ when name.Equals("PRIME TRX40-PRO", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_TRX40_PRO;
            case var _ when name.Equals("PRIME TRX40-PRO S", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_TRX40_PRO_S;
            case var _ when name.Equals("PRIME X299-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X299_A;
            case var _ when name.Equals("PRIME X299-A II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X299_A_II;
            case var _ when name.Equals("PRIME X299-DELUXE", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X299_DELUXE;
            case var _ when name.Equals("PRIME X299-DELUXE II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X299_DELUXE_II;
            case var _ when name.Equals("PRIME X299 EDITION 30", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X299_EDITION_30;
            case var _ when name.Equals("PRIME X399-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X399_A;
            case var _ when name.Equals("Pro WS C422-ACE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_C422_ACE;
            case var _ when name.Equals("Pro WS TRX50-SAGE WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_TRX50_SAGE_WIFI;
            case var _ when name.Equals("Pro WS TRX50-SAGE WIFI A", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_TRX50_SAGE_WIFI_A;
            case var _ when name.Equals("Pro WS W790E-SAGE SE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_W790E_SAGE_SE;
            case var _ when name.Equals("Pro WS W790-ACE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_W790_ACE;
            case var _ when name.Equals("Pro WS W890E-SAGE SE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_W890E_SAGE_SE;
            case var _ when name.Equals("Pro WS W890-SAGE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_W890_SAGE;
            case var _ when name.Equals("Pro WS WRX90E-SAGE SE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_WRX90E_SAGE_SE;
            case var _ when name.Equals("Pro WS X299 SAGE II", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_X299_SAGE_II;
            case var _ when name.Equals("ROG DOMINUS EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_DOMINUS_EXTREME;
            case var _ when name.Equals("ROG RAMPAGE VI APEX", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_RAMPAGE_VI_APEX;
            case var _ when name.Equals("ROG RAMPAGE VI EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_RAMPAGE_VI_EXTREME;
            case var _ when name.Equals("ROG RAMPAGE VI EXTREME ENCORE", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_RAMPAGE_VI_EXTREME_ENCORE;
            case var _ when name.Equals("ROG RAMPAGE VI EXTREME OMEGA", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_RAMPAGE_VI_EXTREME_OMEGA;
            case var _ when name.Equals("ROG STRIX TRX40-E GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_TRX40_E_GAMING;
            case var _ when name.Equals("ROG STRIX TRX40-XE GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_TRX40_XE_GAMING;
            case var _ when name.Equals("ROG STRIX X299-E GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X299_E_GAMING;
            case var _ when name.Equals("ROG STRIX X299-E GAMING II", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X299_E_GAMING_II;
            case var _ when name.Equals("ROG STRIX X299-XE GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X299_XE_GAMING;
            case var _ when name.Equals("ROG STRIX X399-E GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X399_E_GAMING;
            case var _ when name.Equals("ROG ZENITH EXTREME ALPHA", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_ZENITH_EXTREME_ALPHA;
            case var _ when name.Equals("ROG ZENITH II EXTREME ALPHA", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_ZENITH_II_EXTREME_ALPHA;
            case var _ when name.Equals("TUF X299 MARK 1", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_X299_MARK_1;
            case var _ when name.Equals("TUF X299 MARK 2", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_X299_MARK_2;
            case var _ when name.Equals("WS C422 DC", StringComparison.OrdinalIgnoreCase):
                return Model.WS_C422_DC;
            case var _ when name.Equals("WS C422 PRO/SE", StringComparison.OrdinalIgnoreCase):
                return Model.WS_C422_PRO_SE;
            case var _ when name.Equals("WS C422 SAGE/10G", StringComparison.OrdinalIgnoreCase):
                return Model.WS_C422_SAGE_10G;
            case var _ when name.Equals("WS X299 PRO", StringComparison.OrdinalIgnoreCase):
                return Model.WS_X299_PRO;
            case var _ when name.Equals("WS X299 SAGE", StringComparison.OrdinalIgnoreCase):
                return Model.WS_X299_SAGE;
            case var _ when name.Equals("WS X299 SAGE/10G", StringComparison.OrdinalIgnoreCase):
                return Model.WS_X299_SAGE_10G;
            case var _ when name.Equals("A320M-C", StringComparison.OrdinalIgnoreCase):
                return Model.A320M_C;
            case var _ when name.Equals("B350M-DRAGON", StringComparison.OrdinalIgnoreCase):
                return Model.B350M_DRAGON;
            case var _ when name.Equals("B450M-DRAGON", StringComparison.OrdinalIgnoreCase):
                return Model.B450M_DRAGON;
            case var _ when name.Equals("CSM PRO-A3", StringComparison.OrdinalIgnoreCase):
                return Model.CSM_PRO_A3;
            case var _ when name.Equals("EX-A320M-GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.EX_A320M_GAMING;
            case var _ when name.Equals("PRIME A320I-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A320I_K;
            case var _ when name.Equals("PRIME A320M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A320M_A;
            case var _ when name.Equals("PRIME A320M-C R2.0", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A320M_C_R2_0;
            case var _ when name.Equals("PRIME A320M-E", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A320M_E;
            case var _ when name.Equals("PRIME A320M-F", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A320M_F;
            case var _ when name.Equals("PRIME A320M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A320M_K;
            case var _ when name.Equals("PRIME A320M-K/BR", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A320M_K_BR;
            case var _ when name.Equals("PRIME A320M-R", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A320M_R;
            case var _ when name.Equals("PRIME A520M2 FPT", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A520M2_FPT;
            case var _ when name.Equals("PRIME A520M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A520M_A;
            case var _ when name.Equals("PRIME A520M-A II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A520M_A_II;
            case var _ when name.Equals("PRIME A520M-E", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A520M_E;
            case var _ when name.Equals("PRIME A520M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A520M_K;
            case var _ when name.Equals("PRIME A520M-K ARGB", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A520M_K_ARGB;
            case var _ when name.Equals("PRIME A520M-R", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A520M_R;
            case var _ when name.Equals("PRIME B350M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B350M_A;
            case var _ when name.Equals("PRIME B350M-E", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B350M_E;
            case var _ when name.Equals("PRIME B350M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B350M_K;
            case var _ when name.Equals("PRIME B350-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B350_PLUS;
            case var _ when name.Equals("PRIME B450M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B450M_A;
            case var _ when name.Equals("PRIME B450M-A II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B450M_A_II;
            case var _ when name.Equals("PRIME B450M-GAMING/BR", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B450M_GAMING_BR;
            case var _ when name.Equals("PRIME B450M-GAMING II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B450M_GAMING_II;
            case var _ when name.Equals("PRIME B450M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B450M_K;
            case var _ when name.Equals("PRIME B450M-K II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B450M_K_II;
            case var _ when name.Equals("PRIME B450-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B450_PLUS;
            case var _ when name.Equals("PRIME B550M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B550M_A;
            case var _ when name.Equals("PRIME B550M-A AC", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B550M_A_AC;
            case var _ when name.Equals("PRIME B550M-A (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B550M_A_WIFI;
            case var _ when name.Equals("PRIME B550M-A WIFI II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B550M_A_WIFI_II;
            case var _ when name.Equals("PRIME B550M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B550M_K;
            case var _ when name.Equals("PRIME B550M-K ARGB", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B550M_K_ARGB;
            case var _ when name.Equals("PRIME B550M-K WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B550M_K_WIFI;
            case var _ when name.Equals("PRIME B550-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B550_PLUS;
            case var _ when name.Equals("PRIME B550-PLUS AC-HES", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B550_PLUS_AC_HES;
            case var _ when name.Equals("PRIME X370-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X370_A;
            case var _ when name.Equals("PRIME X570-P", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X570_P;
            case var _ when name.Equals("ProArt B550-CREATOR", StringComparison.OrdinalIgnoreCase):
                return Model.PROART_B550_CREATOR;
            case var _ when name.Equals("PRO A320M-R WI-FI", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_A320M_R_WIFI;
            case var _ when name.Equals("PRO A520M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_A520M_C;
            case var _ when name.Equals("Pro A520M-C II", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_A520M_C_II;
            case var _ when name.Equals("Pro B550M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B550M_C;
            case var _ when name.Equals("ROG CROSSHAIR VIII EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_VIII_EXTREME;
            case var _ when name.Equals("ROG CROSSHAIR VII HERO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_VII_HERO;
            case var _ when name.Equals("ROG CROSSHAIR VII HERO (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_VII_HERO_WIFI;
            case var _ when name.Equals("ROG CROSSHAIR VI EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_VI_EXTREME;
            case var _ when name.Equals("ROG CROSSHAIR VI HERO (WI-FI AC)", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_VI_HERO_WIFI_AC;
            case var _ when name.Equals("ROG STRIX B350-F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B350_F_GAMING;
            case var _ when name.Equals("ROG STRIX B350-I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B350_I_GAMING;
            case var _ when name.Equals("ROG STRIX B450-E GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B450_E_GAMING;
            case var _ when name.Equals("ROG STRIX B450-F GAMING II", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B450_F_GAMING_II;
            case var _ when name.Equals("ROG STRIX B450-I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B450_I_GAMING;
            case var _ when name.Equals("ROG STRIX B550-A GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B550_A_GAMING;
            case var _ when name.Equals("ROG STRIX B550-F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B550_F_GAMING;
            case var _ when name.Equals("ROG STRIX B550-F GAMING WIFI II", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B550_F_GAMING_WIFI_II;
            case var _ when name.Equals("ROG STRIX B550-XE GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B550_XE_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX X370-F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X370_F_GAMING;
            case var _ when name.Equals("ROG STRIX X370-I GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X370_I_GAMING;
            case var _ when name.Equals("ROG STRIX X470-F GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X470_F_GAMING;
            case var _ when name.Equals("TUF B350M-PLUS GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B350M_PLUS_GAMING;
            case var _ when name.Equals("TUF B450M-PLUS GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B450M_PLUS_GAMING;
            case var _ when name.Equals("TUF B450M-PRO GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B450M_PRO_GAMING;
            case var _ when name.Equals("TUF B450-PLUS GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B450_PLUS_GAMING;
            case var _ when name.Equals("TUF B450-PRO GAMING", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_B450_PRO_GAMING;
            case var _ when name.Equals("TUF GAMING A520M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_A520M_PLUS;
            case var _ when name.Equals("TUF GAMING A520M-PLUS II", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_A520M_PLUS_II;
            case var _ when name.Equals("TUF GAMING A520M-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_A520M_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B450M-PLUS II", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B450M_PLUS_II;
            case var _ when name.Equals("TUF GAMING B450M-PRO II", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B450M_PRO_II;
            case var _ when name.Equals("TUF GAMING B450M-PRO S", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B450M_PRO_S;
            case var _ when name.Equals("TUF GAMING B550M-E", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B550M_E;
            case var _ when name.Equals("TUF GAMING B550M-E WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B550M_E_WIFI;
            case var _ when name.Equals("TUF GAMING B550M-KIMETSU NO YAIBA", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B550M_KIMETSU_NO_YAIBA;
            case var _ when name.Equals("TUF GAMING B550M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B550M_PLUS;
            case var _ when name.Equals("TUF GAMING B550M-PLUS WIFI II", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B550M_PLUS_WIFI_II;
            case var _ when name.Equals("TUF GAMING B550M-ZAKU (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B550M_ZAKU_WIFI;
            case var _ when name.Equals("TUF GAMING B550-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B550_PLUS;
            case var _ when name.Equals("TUF GAMING B550-PLUS (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B550_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B550-PLUS WIFI II", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B550_PLUS_WIFI_II;
            case var _ when name.Equals("TUF GAMING B550-PRO", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B550_PRO;
            case var _ when name.Equals("TUF GAMING X570-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_X570_PLUS;
            case var _ when name.Equals("TUF GAMING X570-PLUS_BR", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_X570_PLUS_BR;
            case var _ when name.Equals("TUF GAMING X570-PRO (WI-FI)", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_X570_PRO_WIFI;
            case var _ when name.Equals("TUF GAMING X570-PRO WIFI II", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_X570_PRO_WIFI_II;
            case var _ when name.Equals("A620M-AYW WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.A620M_AYW_WIFI;
            case var _ when name.Equals("A620M-F GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.A620M_F_GAMING_WIFI;
            case var _ when name.Equals("B650EM MAX GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B650EM_MAX_GAMING_WIFI;
            case var _ when name.Equals("B650E MAX GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B650E_MAX_GAMING_WIFI;
            case var _ when name.Equals("B650E MAX GAMING WIFI W", StringComparison.OrdinalIgnoreCase):
                return Model.B650E_MAX_GAMING_WIFI_W;
            case var _ when name.Equals("B650M-AYW WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B650M_AYW_WIFI;
            case var _ when name.Equals("B840M AYW GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_AYW_GAMING_WIFI;
            case var _ when name.Equals("B840M MAX GAMING AX", StringComparison.OrdinalIgnoreCase):
                return Model.B840M_MAX_GAMING_AX;
            case var _ when name.Equals("B850M AYW GAMING OC WIFI7 W", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_AYW_GAMING_OC_WIFI7_W;
            case var _ when name.Equals("B850M AYW GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_AYW_GAMING_WIFI;
            case var _ when name.Equals("B850M-E AYW GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_E_AYW_GAMING_WIFI;
            case var _ when name.Equals("B850M-G", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_G;
            case var _ when name.Equals("B850M MAX GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B850M_MAX_GAMING_WIFI;
            case var _ when name.Equals("B850 MAX GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.B850_MAX_GAMING_WIFI;
            case var _ when name.Equals("B850 MAX GAMING WIFI W", StringComparison.OrdinalIgnoreCase):
                return Model.B850_MAX_GAMING_WIFI_W;
            case var _ when name.Equals("EX-B650EM-V7 PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B650EM_V7_PLUS;
            case var _ when name.Equals("EX-B650M-V7", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B650M_V7;
            case var _ when name.Equals("EX-B650M-V7 PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B650M_V7_PLUS;
            case var _ when name.Equals("EX-B850M-V7", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B850M_V7;
            case var _ when name.Equals("EX-B850M-V9", StringComparison.OrdinalIgnoreCase):
                return Model.EX_B850M_V9;
            case var _ when name.Equals("PRIME A620AM-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A620AM_A;
            case var _ when name.Equals("PRIME A620AM-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A620AM_K;
            case var _ when name.Equals("PRIME A620A-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A620A_PLUS_WIFI;
            case var _ when name.Equals("PRIME A620M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A620M_A;
            case var _ when name.Equals("PRIME A620M-E", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A620M_E;
            case var _ when name.Equals("PRIME A620M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A620M_K;
            case var _ when name.Equals("PRIME A620-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A620_PLUS_WIFI;
            case var _ when name.Equals("PRIME A620-PLUS WIFI6", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_A620_PLUS_WIFI6;
            case var _ when name.Equals("PRIME B650EM-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650EM_A;
            case var _ when name.Equals("PRIME B650EM-A WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650EM_A_WIFI;
            case var _ when name.Equals("PRIME B650M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650M_A;
            case var _ when name.Equals("PRIME B650M-A AX", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650M_A_AX;
            case var _ when name.Equals("PRIME B650M-A AX6", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650M_A_AX6;
            case var _ when name.Equals("PRIME B650M-A AX6 II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650M_A_AX6_II;
            case var _ when name.Equals("PRIME B650M-A AX II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650M_A_AX_II;
            case var _ when name.Equals("PRIME B650M-A II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650M_A_II;
            case var _ when name.Equals("PRIME B650M-A WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650M_A_WIFI;
            case var _ when name.Equals("PRIME B650M-A WIFI II", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650M_A_WIFI_II;
            case var _ when name.Equals("PRIME B650M-F", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650M_F;
            case var _ when name.Equals("PRIME B650M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650M_K;
            case var _ when name.Equals("PRIME B650M-R", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650M_R;
            case var _ when name.Equals("PRIME B650-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B650_PLUS_WIFI;
            case var _ when name.Equals("PRIME B840M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B840M_A;
            case var _ when name.Equals("PRIME B840M-A WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B840M_A_WIFI;
            case var _ when name.Equals("PRIME B840M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B840M_K;
            case var _ when name.Equals("PRIME B840M-R", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B840M_R;
            case var _ when name.Equals("PRIME B840-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B840_PLUS_WIFI;
            case var _ when name.Equals("PRIME B850M-A", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B850M_A;
            case var _ when name.Equals("PRIME B850M-A WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B850M_A_WIFI;
            case var _ when name.Equals("PRIME B850M-K", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B850M_K;
            case var _ when name.Equals("PRIME B850-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B850_PLUS;
            case var _ when name.Equals("PRIME B850-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_B850_PLUS_WIFI;
            case var _ when name.Equals("PRIME X670E-P", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X670E_P;
            case var _ when name.Equals("PRIME X670E-PRO WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X670E_PRO_WIFI;
            case var _ when name.Equals("PRIME X670-P", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X670_P;
            case var _ when name.Equals("PRIME X670-P WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X670_P_WIFI;
            case var _ when name.Equals("PRIME X870-P WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.PRIME_X870_P_WIFI;
            case var _ when name.Equals("ProArt B650-CREATOR", StringComparison.OrdinalIgnoreCase):
                return Model.PROART_B650_CREATOR;
            case var _ when name.Equals("ProArt B850-CREATOR WIFI NEO", StringComparison.OrdinalIgnoreCase):
                return Model.PROART_B850_CREATOR_WIFI_NEO;
            case var _ when name.Equals("Pro A620AM-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_A620AM_C;
            case var _ when name.Equals("Pro A620AT", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_A620AT;
            case var _ when name.Equals("Pro A620M-C", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_A620M_C;
            case var _ when name.Equals("Pro A620M-DASH", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_A620M_DASH;
            case var _ when name.Equals("Pro B650M-CT", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_B650M_CT;
            case var _ when name.Equals("Pro WS B850M-ACE SE", StringComparison.OrdinalIgnoreCase):
                return Model.PRO_WS_B850M_ACE_SE;
            case var _ when name.Equals("ROG CROSSHAIR 2006", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_2006;
            case var _ when name.Equals("ROG CROSSHAIR X870E EDITION 20", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_X870E_EDITION_20;
            case var _ when name.Equals("ROG CROSSHAIR X870E EXTREME", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_CROSSHAIR_X870E_EXTREME;
            case var _ when name.Equals("ROG STRIX B650E-E GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B650E_E_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B650E-F GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B650E_F_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B650E-I GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B650E_I_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B650-A GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B650_A_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B850-A GAMING WIFI7 NEO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B850_A_GAMING_WIFI7_NEO;
            case var _ when name.Equals("ROG STRIX B850-A GAMING WIFI7 S NEO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B850_A_GAMING_WIFI7_S_NEO;
            case var _ when name.Equals("ROG STRIX B850-F GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B850_F_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B850-F GAMING WIFI7 NEO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B850_F_GAMING_WIFI7_NEO;
            case var _ when name.Equals("ROG STRIX B850-G GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B850_G_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX B850-G GAMING WIFI S", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B850_G_GAMING_WIFI_S;
            case var _ when name.Equals("ROG STRIX B850-I GAMING WIFI7 W", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_B850_I_GAMING_WIFI7_W;
            case var _ when name.Equals("ROG STRIX X670E-I GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X670E_I_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX X870E-A GAMING WIFI7 NEO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X870E_A_GAMING_WIFI7_NEO;
            case var _ when name.Equals("ROG STRIX X870E-E GAMING WIFI7 NEO", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X870E_E_GAMING_WIFI7_NEO;
            case var _ when name.Equals("ROG STRIX X870E-H GAMING WIFI7 HATSUNE MIKU EDITION", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X870E_H_GAMING_WIFI7_HATSUNE_MIKU_EDITION;
            case var _ when name.Equals("ROG STRIX X870E-H GAMING WIFI7 S HATSUNE MIKU EDITION", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X870E_H_GAMING_WIFI7_S_HATSUNE_MIKU_EDITION;
            case var _ when name.Equals("ROG STRIX X870-A GAMING WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X870_A_GAMING_WIFI;
            case var _ when name.Equals("ROG STRIX X870-A GAMING WIFI S", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X870_A_GAMING_WIFI_S;
            case var _ when name.Equals("ROG STRIX X870-H GAMING WIFI7 S", StringComparison.OrdinalIgnoreCase):
                return Model.ROG_STRIX_X870_H_GAMING_WIFI7_S;
            case var _ when name.Equals("TUF GAMING A620AM-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_A620AM_PLUS;
            case var _ when name.Equals("TUF GAMING A620AM-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_A620AM_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING A620M-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_A620M_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING A620-PRO WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_A620_PRO_WIFI;
            case var _ when name.Equals("TUF GAMING B650EM-E WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B650EM_E_WIFI;
            case var _ when name.Equals("TUF GAMING B650EM-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B650EM_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B650E-E WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B650E_E_WIFI;
            case var _ when name.Equals("TUF GAMING B650E-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B650E_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B650M-E", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B650M_E;
            case var _ when name.Equals("TUF GAMING B650M-E WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B650M_E_WIFI;
            case var _ when name.Equals("TUF GAMING B650M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B650M_PLUS;
            case var _ when name.Equals("TUF GAMING B650M-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B650M_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B650-E WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B650_E_WIFI;
            case var _ when name.Equals("TUF GAMING B650-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B650_PLUS;
            case var _ when name.Equals("TUF GAMING B650-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B650_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B850I WIFI NEO", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B850I_WIFI_NEO;
            case var _ when name.Equals("TUF GAMING B850M-E WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B850M_E_WIFI;
            case var _ when name.Equals("TUF GAMING B850M-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B850M_PLUS;
            case var _ when name.Equals("TUF GAMING B850M-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B850M_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B850M-PLUS WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B850M_PLUS_WIFI7;
            case var _ when name.Equals("TUF GAMING B850M-PLUS WIFI7 W", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B850M_PLUS_WIFI7_W;
            case var _ when name.Equals("TUF GAMING B850M WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B850M_WIFI;
            case var _ when name.Equals("TUF GAMING B850-E WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B850_E_WIFI;
            case var _ when name.Equals("TUF GAMING B850-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B850_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING B850-PRO WIFI7 W NEO", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_B850_PRO_WIFI7_W_NEO;
            case var _ when name.Equals("TUF GAMING X670E-PLUS", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_X670E_PLUS;
            case var _ when name.Equals("TUF GAMING X670E-PLUS WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_X670E_PLUS_WIFI;
            case var _ when name.Equals("TUF GAMING X870E-PLUS WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.TUF_GAMING_X870E_PLUS_WIFI7;
            case var _ when name.Equals("TX GAMING B650EM WIFI W", StringComparison.OrdinalIgnoreCase):
                return Model.TX_GAMING_B650EM_WIFI_W;
            case var _ when name.Equals("TX GAMING B850M WIFI S HATSUNE MIKU", StringComparison.OrdinalIgnoreCase):
                return Model.TX_GAMING_B850M_WIFI_S_HATSUNE_MIKU;
            case var _ when name.Equals("TX GAMING B850M WIFI W", StringComparison.OrdinalIgnoreCase):
                return Model.TX_GAMING_B850M_WIFI_W;
            case var _ when name.Equals("X870 AYW GAMING WIFI W", StringComparison.OrdinalIgnoreCase):
                return Model.X870_AYW_GAMING_WIFI_W;
            case var _ when name.Equals("X870 MAX GAMING WIFI7", StringComparison.OrdinalIgnoreCase):
                return Model.X870_MAX_GAMING_WIFI7;
            case var _ when name.Equals("X870 MAX GAMING WIFI7 W", StringComparison.OrdinalIgnoreCase):
                return Model.X870_MAX_GAMING_WIFI7_W;
            case var _ when name.Equals("FRANBMCP03", StringComparison.OrdinalIgnoreCase):
                return Model.FRANBMCP03;
            case var _ when name.Equals("FRANBMCP06", StringComparison.OrdinalIgnoreCase):
                return Model.FRANBMCP06;
            case var _ when name.Equals("FRANBMCP08", StringComparison.OrdinalIgnoreCase):
                return Model.FRANBMCP08;
            case var _ when name.Equals("FRANBMCP0A", StringComparison.OrdinalIgnoreCase):
                return Model.FRANBMCP0A;
            case var _ when name.Equals("FRANBMCP0B", StringComparison.OrdinalIgnoreCase):
                return Model.FRANBMCP0B;
            case var _ when name.Equals("FRANBMCP0C", StringComparison.OrdinalIgnoreCase):
                return Model.FRANBMCP0C;
            case var _ when name.Equals("FRANGACP04", StringComparison.OrdinalIgnoreCase):
                return Model.FRANGACP04;
            case var _ when name.Equals("FRANGACP06", StringComparison.OrdinalIgnoreCase):
                return Model.FRANGACP06;
            case var _ when name.Equals("FRANGACP08", StringComparison.OrdinalIgnoreCase):
                return Model.FRANGACP08;
            case var _ when name.Equals("FRANMACP04", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMACP04;
            case var _ when name.Equals("FRANMACP06", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMACP06;
            case var _ when name.Equals("FRANMACP08", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMACP08;
            case var _ when name.Equals("FRANMBCP04", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMBCP04;
            case var _ when name.Equals("FRANMCCP04", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMCCP04;
            case var _ when name.Equals("FRANMCCP06", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMCCP06;
            case var _ when name.Equals("FRANMCCP07", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMCCP07;
            case var _ when name.Equals("FRANMDCP05", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMDCP05;
            case var _ when name.Equals("FRANMDCP07", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMDCP07;
            case var _ when name.Equals("FRANMECP02", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMECP02;
            case var _ when name.Equals("FRANMECP05", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMECP05;
            case var _ when name.Equals("FRANMECP06", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMECP06;
            case var _ when name.Equals("FRANMZCP07", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMZCP07;
            case var _ when name.Equals("FRANMZCP09", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMZCP09;
            case var _ when name.Equals("FRANMFCP02", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMFCP02;
            case var _ when name.Equals("FRANMFCP04", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMFCP04;
            case var _ when name.Equals("FRANMFCP06", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMFCP06;
            case var _ when name.Equals("FRAPMACP03", StringComparison.OrdinalIgnoreCase):
                return Model.FRAPMACP03;
            case var _ when name.Equals("FRAPMACP05", StringComparison.OrdinalIgnoreCase):
                return Model.FRAPMACP05;
            case var _ when name.Equals("FRANMGCP05", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMGCP05;
            case var _ when name.Equals("FRANMGCP07", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMGCP07;
            case var _ when name.Equals("FRANMGCP09", StringComparison.OrdinalIgnoreCase):
                return Model.FRANMGCP09;
            case var _ when name.Equals("EM_APX938_V2.0", StringComparison.OrdinalIgnoreCase):
                return Model.EM_APX938_V2_0;
            case var _ when name.Equals("SAPPHIRE A520M-E", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_A520M_E;
            case var _ when name.Equals("SAPPHIRE B450M-E", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_B450M_E;
            case var _ when name.Equals("SAPPHIRE B650M E", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("SAPPHIRE B650M-E", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_B650M_E;
            case var _ when name.Equals("7D752", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_NITRO_PLUS_B550I;
            case var _ when name.Equals("SAPPHIRE NITRO+ B650A WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_NITRO_PLUS_B650A_WIFI;
            case var _ when name.Equals("7D771", StringComparison.OrdinalIgnoreCase): // The board's name in the BIOS
                return Model.SAPPHIRE_NITRO_PLUS_B650I_WIFI;
            case var _ when name.Equals("SAPPHIRE NITRO+ B650M WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_NITRO_PLUS_B650M_WIFI;
            case var _ when name.Equals("SAPPHIRE NITRO+ B850A WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_NITRO_PLUS_B850A_WIFI;
            case var _ when name.Equals("SAPPHIRE NITRO+ B850A WIFI 7", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_NITRO_PLUS_B850A_WIFI_7;
            case var _ when name.Equals("SAPPHIRE NITRO+ B850M WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_NITRO_PLUS_B850M_WIFI;
            case var _ when name.Equals("SAPPHIRE NITRO+ X870EA PhantomLink", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_NITRO_PLUS_X870EA_PHANTOMLINK;
            case var _ when name.Equals("SAPPHIRE NITRO+ X870EA PhantomLink PE", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_NITRO_PLUS_X870EA_PHANTOMLINK_PE;
            case var _ when name.Equals("SAPPHIRE PULSE A620AM", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_PULSE_A620AM;
            case var _ when name.Equals("SAPPHIRE PULSE A620AM WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_PULSE_A620AM_WIFI;
            case var _ when name.Equals("SAPPHIRE PULSE B550M", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_PULSE_B550M;
            case var _ when name.Equals("SAPPHIRE PULSE B650A WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_PULSE_B650A_WIFI;
            case var _ when name.Equals("SAPPHIRE PULSE B650M", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_PULSE_B650M;
            case var _ when name.Equals("SAPPHIRE PULSE B650M WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_PULSE_B650M_WIFI;
            case var _ when name.Equals("SAPPHIRE PULSE B650MP WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_PULSE_B650MP_WIFI;
            case var _ when name.Equals("SAPPHIRE PULSE B850M WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_PULSE_B850M_WIFI;
            case var _ when name.Equals("SAPPHIRE PULSE B850MP WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_PULSE_B850MP_WIFI;
            case var _ when name.Equals("SAPPHIRE PURE B650M WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_PURE_B650M_WIFI;
            case var _ when name.Equals("SAPPHIRE PURE B850A WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_PURE_B850A_WIFI;
            case var _ when name.Equals("SAPPHIRE PURE B850A WIFI 7", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_PURE_B850A_WIFI_7;
            case var _ when name.Equals("SAPPHIRE PURE B850M WIFI", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_PURE_B850M_WIFI;
            case var _ when name.Equals("SAPPHIRE PURE X870A WIFI 7", StringComparison.OrdinalIgnoreCase):
                return Model.SAPPHIRE_PURE_X870A_WIFI_7;
            case var _ when name.Equals("Base Board Product Name", StringComparison.OrdinalIgnoreCase):
            case var _ when name.Equals("To be filled by O.E.M.", StringComparison.OrdinalIgnoreCase):
                return Model.Unknown;
            default:
                return Model.Unknown;
        }
    }
}
