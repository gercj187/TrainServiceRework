using System;
using System.Collections.Generic;

// Keys of all texts. The texts themselves are NOT in the DLL – they live in lang\<code>.json (see Loc.cs).
// The game's own UI (license names, job names for other mods via I2) reads them from an own I2 source that is
// filled once from the language files (TrainServiceReworkLocalization.cs).

namespace TrainServiceRework
{
    // =========================================================
    // TRAIN SERVICE REWORK TRANSLATIONS
    // =========================================================
    public static class TrainServiceReworkTranslations
    {
        public const string DamagedFreightJobTypeKey = "train_service_rework/job/damaged_freight";
        public const string RepairEmptyHaulJobTypeKey = "train_service_rework/job/repair_empty_haul";
        public const string DecommissionJobTypeKey = "train_service_rework/job/decommission";
        public const string OverhaulJobTypeKey = "train_service_rework/job/overhaul";

        // Ausrangieren / bad order set-out booklet
        public const string ShuntingOutDescKey = "train_service_rework/so/description";
        public const string ShuntingOutSortTypeKey = "train_service_rework/so/sort_type";
        public const string ShuntingOutSortDescKey = "train_service_rework/so/sort_desc";
        public const string ShuntingOutDepartTypeKey = "train_service_rework/so/depart_type";
        public const string ShuntingOutDepartDescKey = "train_service_rework/so/depart_desc";
        public const string ShuntingOutParkDescKey = "train_service_rework/so/park_desc";

        // special haul
        public const string DamagedFreightCareKey = "train_service_rework/job/damaged_freight_care";

        // maintenance (SM)
        public const string MaintenanceJobTypeKey = "train_service_rework/job/maintenance";
        public const string MaintenanceDescKey = "train_service_rework/ms/description";
        public const string MaintenanceShuntTypeKey = "train_service_rework/ms/shunt_type";
        public const string MaintenanceShuntDescKey = "train_service_rework/ms/shunt_desc";
        public const string MaintenanceRepairTypeKey = "train_service_rework/ms/repair_type";
        public const string MaintenanceRepairDescKey = "train_service_rework/ms/repair_desc";
        public const string MaintenanceParkDescKey = "train_service_rework/ms/park_desc";
        public const string MaintenanceReportRepairKey = "train_service_rework/ms/report_repair";
        public const string MaintenanceCostKey = "train_service_rework/ms/repair_cost";
        public const string MaintenanceProfitKey = "train_service_rework/ms/profit";
        public const string MaintenanceCostLabelKey = "train_service_rework/ms/repair_cost_label";
        public const string RepairNeedsJobKey = "train_service_rework/ms/repair_needs_job";
        public const string RepairNoJobKey = "train_service_rework/ms/repair_no_job";

        // shunting sorting (SS)
        public const string SortingJobTypeKey = "train_service_rework/job/sorting";
        public const string SortingDescKey = "train_service_rework/ss/description";
        public const string SortingPickupDescKey = "train_service_rework/ss/pickup_desc";
        public const string SortingParkDescKey = "train_service_rework/ss/park_desc";

        // licenses (name, "_desc" = description)
        public const string LicenseFreightKey = "train_service_rework/license/freight_maintenance";
        public const string LicensePassengerKey = "train_service_rework/license/passenger_maintenance";

        // Immersive Service – pit stop displays
        public const string PitDurationKey = "train_service_rework/pit/duration";
        public const string PitRemainingKey = "train_service_rework/pit/remaining";

        private const string SettingsPrefix = "train_service_rework/settings/";
        private const string TipPrefix = "train_service_rework/tip/";

        private static TranslationInjector? injector;

        /// <summary>file name in lang\ → game language of the I2 source</summary>
        private static readonly Dictionary<string, DVLanguage> FileLanguages = new Dictionary<string, DVLanguage>(StringComparer.OrdinalIgnoreCase)
        {
            ["en"] = DVLanguage.English, ["bg"] = DVLanguage.Bulgarian, ["zh-CN"] = DVLanguage.Chinese_Simple,
            ["zh-TW"] = DVLanguage.Chinese_Trad, ["cs"] = DVLanguage.Czech, ["da"] = DVLanguage.Danish,
            ["nl"] = DVLanguage.Dutch, ["fi"] = DVLanguage.Finnish, ["fr"] = DVLanguage.French,
            ["de"] = DVLanguage.German, ["hi"] = DVLanguage.Hindi, ["hu"] = DVLanguage.Hungarian,
            ["it"] = DVLanguage.Italian, ["ja"] = DVLanguage.Japanese, ["ko"] = DVLanguage.Korean,
            ["no"] = DVLanguage.Norwegian, ["pl"] = DVLanguage.Polish, ["pt-PT"] = DVLanguage.Portuguese,
            ["pt-BR"] = DVLanguage.Portuguese_BR, ["ro"] = DVLanguage.Romanian, ["ru"] = DVLanguage.Russian,
            ["sk"] = DVLanguage.Slovak, ["es"] = DVLanguage.Spanish, ["sv"] = DVLanguage.Swedish,
            ["tr"] = DVLanguage.Turkish, ["uk"] = DVLanguage.Ukrainian
        };

        /// <summary>
        /// Once at mod start (after Loc.Init): copies the texts of all language files into the own I2 source, so the
        /// game finds license names etc. in every language. Missing keys of a language get the English text.
        /// </summary>
        public static void Initialize()
        {
            if (injector != null)
                return;

            TranslationInjector translations = new TranslationInjector("CJ187.TrainServiceRework");
            injector = translations;

            int count = 0;

            foreach (KeyValuePair<string, DVLanguage> pair in FileLanguages)
            {
                Loc.Languages.TryGetValue(pair.Key, out Dictionary<string, string>? texts);

                foreach (KeyValuePair<string, string> en in Loc.English)
                {
                    string text = texts != null && texts.TryGetValue(en.Key, out string value) ? value : en.Value;
                    translations.AddTranslation(en.Key, pair.Value, text);
                    count++;
                }
            }

            Main.Log($"TRANSLATIONS -> {Loc.English.Count} keys from lang\\ prepared for the game ({count} texts)");
        }

        public static string S(string id) => SettingsPrefix + id;
        public static string T(string id) => TipPrefix + id;
    }
}
