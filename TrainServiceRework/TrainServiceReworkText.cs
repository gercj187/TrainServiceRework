// File: TrainServiceReworkText.cs
//
// Text cache: every static text of the settings GUI and of the pit stop displays is built once at mod start and
// again only when Loc.LanguageChanged fires. OnGUI / Update read only these fields – no lookup per frame.

using System.IO;

namespace TrainServiceRework
{
    internal static class UiText
    {
        private static string S(string id) => Loc.T(TrainServiceReworkTranslations.S(id));
        private static string T(string id) => Loc.T(TrainServiceReworkTranslations.T(id));

        /// <summary>Raised by every Build() – caches of live tooltips compare it and rebuild their text.</summary>
        public static int Version { get; private set; }

        // ---------------- settings: labels ----------------
        public static string SectionImmersive = "";
        public static string Enabled = "";
        public static string MaxParallel = "";
        public static string TimeHeader = "";
        public static string ResBody = "", ResWheels = "", ResMech = "", ResElec = "";
        public static string ResFuel = "", ResOil = "", ResSand = "", ResElectric = "";
        public static string Refund = "";
        public static string SectionBe2 = "";
        public static string Be2Capacity = "";
        public static string SectionDamaged = "";
        public static string DamagedEnabled = "";
        public static string DamagedThreshold = "";
        public static string SoftThreshold = "";
        public static string SoftChance = "";
        public static string SpecialFactor = "";
        public static string UnitSeconds = "";
        public static string Debug = "";
        public static string Logs = "";
        public static string OwnLogFile = "";

        // ---------------- settings: tooltips (static) ----------------
        public static string TipEnabled = "";
        public static string TipRefund = "";
        public static string TipDamagedEnabled = "";
        public static string TipDebug = "";
        public static string TipLogs = "";
        public static string TipOwnLogFile = "";

        // ---------------- settings: tooltip formats (live values) ----------------
        public static string FmtMaxParallel = "";
        public static string FmtSeconds = "";
        public static string FmtBe2Capacity = "";
        public static string FmtDamagedThreshold = "";
        public static string FmtSoftThreshold = "";
        public static string FmtSoftChance = "";
        public static string FmtSpecialFactor = "";
        public static string UnitPercent = "", UnitLitre = "", UnitGeneric = "";

        // ---------------- in game ----------------
        public static string PitDuration = "";
        public static string PitRemaining = "";
        public static string RepairNeedsJob = "";
        public static string RepairNoJob = "";

        public static void Build()
        {
            SectionImmersive = S("section_immersive");
            Enabled = S("enabled");
            MaxParallel = S("max_parallel");
            TimeHeader = S("time_header");
            ResBody = S("res_body");
            ResWheels = S("res_wheels");
            ResMech = S("res_mech");
            ResElec = S("res_elec");
            ResFuel = S("res_fuel");
            ResOil = S("res_oil");
            ResSand = S("res_sand");
            ResElectric = S("res_electric");
            Refund = S("refund");
            SectionBe2 = S("section_be2");
            Be2Capacity = S("be2_capacity");
            SectionDamaged = S("section_damaged");
            DamagedEnabled = S("damaged_enabled");
            DamagedThreshold = S("damaged_threshold") + " (%)";
            SoftThreshold = S("soft_threshold") + " (%)";
            SoftChance = S("soft_chance") + " (%)";
            SpecialFactor = S("special_factor");
            UnitSeconds = S("unit_seconds");
            Debug = S("debug");
            Logs = S("logs");
            OwnLogFile = S("own_logfile");

            TipEnabled = T("enabled");
            TipRefund = T("refund");
            TipDamagedEnabled = T("damaged_enabled");
            TipDebug = T("debug");
            TipLogs = T("logs");
            TipOwnLogFile = Loc.T(TrainServiceReworkTranslations.T("own_logfile"), ModLog.FilePath, Path.GetFileName(ModLog.PrevFilePath));

            FmtMaxParallel = T("max_parallel");
            FmtSeconds = T("seconds");
            FmtBe2Capacity = T("be2_capacity");
            FmtDamagedThreshold = T("damaged_threshold");
            FmtSoftThreshold = T("soft_threshold");
            FmtSoftChance = T("soft_chance");
            FmtSpecialFactor = T("special_factor") + "\n" + T("special_factor_crane");
            UnitPercent = T("unit_percent");
            UnitLitre = T("unit_litre");
            UnitGeneric = T("unit_generic");

            PitDuration = Loc.T(TrainServiceReworkTranslations.PitDurationKey);
            PitRemaining = Loc.T(TrainServiceReworkTranslations.PitRemainingKey);
            RepairNeedsJob = Loc.T(TrainServiceReworkTranslations.RepairNeedsJobKey);
            RepairNoJob = Loc.T(TrainServiceReworkTranslations.RepairNoJobKey);

            Version++;
        }
    }

    /// <summary>
    /// Tooltip text with live values: formatted again only when one of the values or the language changed.
    /// </summary>
    internal sealed class LiveTip
    {
        private float a = float.NaN, b = float.NaN, c = float.NaN;
        private int version = -1;

        public string Text = "";

        /// <summary>true = values or language changed → caller sets Text anew.</summary>
        public bool Changed(float valueA, float valueB = 0f, float valueC = 0f)
        {
            if (version == UiText.Version && valueA.Equals(a) && valueB.Equals(b) && valueC.Equals(c))
                return false;

            version = UiText.Version;
            a = valueA;
            b = valueB;
            c = valueC;
            return true;
        }
    }
}
