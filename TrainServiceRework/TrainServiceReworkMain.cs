using System;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;
using DV.ThingTypes;

namespace TrainServiceRework
{
    public class Settings : UnityModManager.ModSettings
    {
        // =====================================================
        // DEBUG (behind the debug master switch, bottom right)
        // =====================================================
        public bool DebugOptions = false;
        public bool EnableLogs = true;      // debug logs – on from installation
        public bool OwnLogFile = true;      // own log file – on from installation

        // =====================================================
        // IMMERSIVE SERVICE
        // =====================================================
        public bool ImmersiveService = true;
        public int MaxParallelModules = 2;

        // seconds per display unit
        // (water and coal are excluded – they already have their own filling animation)
        public float SecondsFuel = 0.3f;
        public float SecondsOil = 0.6f;
        public float SecondsSand = 0.5f;
        public float SecondsElectric = 15f;       // 0.25 min per battery unit
        public float SecondsBody = 5f;
        public float SecondsWheels = 5f;
        public float SecondsMechanical = 6f;
        public float SecondsElectrical = 6f;

        public bool RefundUnfinished = true;

        // =====================================================
        // DAMAGED CAR JOBS
        // =====================================================
        public bool DamagedJobs = true;
        public float DamagedThreshold = 50f;
        public float SoftDamagedThreshold = 75f;
        public float SoftDamagedChance = 10f;
        public float SpecialVehiclePayFactor = 3f;   // crane, crew vehicles, mod cars (×2 – ×5)
        public float OverhaulPayFactor = 1.25f;

        // =====================================================
        // BE2 BATTERY
        // =====================================================
        public float Be2BatteryCapacity = 25f;

        // settings migration (1 = before the BE2 battery / charging time change, 2 = before debug logs on by default)
        public int SettingsVersion = 1;

        public override void Save(UnityModManager.ModEntry modEntry)
        {
            Save(this, modEntry);
        }

        // =====================================================
        // GUI
        // =====================================================
        private static GUIStyle? tipStyle;
        private static GUIStyle? headerStyle;
        private static readonly GUIContent tipContent = new GUIContent(" ?");

        // tooltips with live values (formatted again only when a value or the language changes)
        private static readonly LiveTip tipParallel = new LiveTip();
        private static readonly LiveTip tipBe2 = new LiveTip();
        private static readonly LiveTip tipThreshold = new LiveTip();
        private static readonly LiveTip tipSoft = new LiveTip();
        private static readonly LiveTip tipChance = new LiveTip();
        private static readonly LiveTip tipSpecial = new LiveTip();
        private static readonly LiveTip tipBody = new LiveTip(), tipWheels = new LiveTip(), tipMech = new LiveTip(), tipElec = new LiveTip();
        private static readonly LiveTip tipFuel = new LiveTip(), tipOil = new LiveTip(), tipSand = new LiveTip(), tipElectric = new LiveTip();

        public void Draw(UnityModManager.ModEntry modEntry)
        {
            EnsureStyles();
            CaptureArea();

            bool logsBefore = OwnLogFile;

            // Clients in multiplayer: the host decides the service settings (they are hidden here).
            if (!ImmersiveServiceMultiplayer.IsClientOnly)
            {
                GUILayout.Label(UiText.SectionImmersive, headerStyle);

                ImmersiveService = Toggle(ImmersiveService, UiText.Enabled, UiText.TipEnabled);

                if (ImmersiveService)
                {
                    if (tipParallel.Changed(MaxParallelModules))
                        tipParallel.Text = TipParallel();

                    MaxParallelModules = IntSlider(UiText.MaxParallel, MaxParallelModules, 1, 8, tipParallel.Text);

                    GUILayout.Space(6f);
                    GUILayout.Label(UiText.TimeHeader, headerStyle);

                    SecondsBody = SecondsSlider(ResourceType.Car_DMG, UiText.ResBody, tipBody, SecondsBody, 30f, 0.1f);
                    SecondsWheels = SecondsSlider(ResourceType.Wheels_DMG, UiText.ResWheels, tipWheels, SecondsWheels, 30f, 0.1f);
                    SecondsMechanical = SecondsSlider(ResourceType.MechanicalPowertrain_DMG, UiText.ResMech, tipMech, SecondsMechanical, 30f, 0.1f);
                    SecondsElectrical = SecondsSlider(ResourceType.ElectricalPowertrain_DMG, UiText.ResElec, tipElec, SecondsElectrical, 30f, 0.1f);
                    SecondsFuel = SecondsSlider(ResourceType.Fuel, UiText.ResFuel, tipFuel, SecondsFuel, 2f, 0.01f);
                    SecondsOil = SecondsSlider(ResourceType.Oil, UiText.ResOil, tipOil, SecondsOil, 5f, 0.01f);
                    SecondsSand = SecondsSlider(ResourceType.Sand, UiText.ResSand, tipSand, SecondsSand, 5f, 0.01f);
                    SecondsElectric = SecondsSlider(ResourceType.ElectricCharge, UiText.ResElectric, tipElectric, SecondsElectric, 60f, 0.25f);

                    GUILayout.Space(6f);

                    RefundUnfinished = Toggle(RefundUnfinished, UiText.Refund, UiText.TipRefund);
                }

                GUILayout.Space(10f);

                // ---------------- BE2 battery ----------------
                GUILayout.Label(UiText.SectionBe2, headerStyle);

                if (tipBe2.Changed(Mathf.Round(Be2BatteryCapacity), SecondsElectric))
                    tipBe2.Text = TipBe2Capacity();

                Be2BatteryCapacity = IntSlider(UiText.Be2Capacity,
                    Mathf.RoundToInt(Be2BatteryCapacity), (int)TrainServiceRework.Be2BatteryCapacity.MinCapacity, 360, tipBe2.Text);

                GUILayout.Space(10f);

                // ---------------- damaged car jobs ----------------
                GUILayout.Label(UiText.SectionDamaged, headerStyle);

                DamagedJobs = Toggle(DamagedJobs, UiText.DamagedEnabled, UiText.TipDamagedEnabled);

                if (DamagedJobs)
                {
                    int hard = Mathf.RoundToInt(DamagedThreshold);
                    int soft = Mathf.RoundToInt(SoftDamagedThreshold);
                    int chance = Mathf.RoundToInt(SoftDamagedChance);

                    if (tipThreshold.Changed(hard))
                        tipThreshold.Text = Format(UiText.FmtDamagedThreshold, hard);

                    if (tipSoft.Changed(soft, hard, chance))
                        tipSoft.Text = Format(UiText.FmtSoftThreshold, soft, hard, chance);

                    if (tipChance.Changed(chance, hard, soft))
                        tipChance.Text = Format(UiText.FmtSoftChance, chance, hard, soft);

                    if (tipSpecial.Changed(SpecialVehiclePayFactor))
                        tipSpecial.Text = Format(UiText.FmtSpecialFactor, SpecialVehiclePayFactor.ToString("0.00"),
                            Mathf.RoundToInt(1000f * SpecialVehiclePayFactor));

                    DamagedThreshold = IntSlider(UiText.DamagedThreshold, hard, 10, 90, tipThreshold.Text);

                    // first threshold: may become a damaged car when it gets a new job (chance)
                    SoftDamagedThreshold = Mathf.Max(DamagedThreshold, IntSlider(UiText.SoftThreshold, soft, 10, 99, tipSoft.Text));

                    SoftDamagedChance = IntSlider(UiText.SoftChance, chance, 0, 100, tipChance.Text);

                    // special vehicles (crane, crew vehicles, mod cars): payment factor of their repair jobs
                    SpecialVehiclePayFactor = FactorSlider(UiText.SpecialFactor, SpecialVehiclePayFactor, 2f, 5f, tipSpecial.Text);
                }

                GUILayout.Space(10f);
            }

            // ---------------- debug (local settings, also for clients) ----------------
            if (DebugOptions)
            {
                EnableLogs = RightToggle(EnableLogs, UiText.Logs, UiText.TipLogs);
                OwnLogFile = RightToggle(OwnLogFile, UiText.OwnLogFile, UiText.TipOwnLogFile);
            }

            // debug master switch: bottom right, like in all own mods
            DebugOptions = RightToggle(DebugOptions, UiText.Debug, UiText.TipDebug);

            if (OwnLogFile != logsBefore)
                ModLog.SetEnabled(OwnLogFile);

            // changes apply right away (local settings only; host settings are never touched)
            if (GUI.changed && !ImmersiveServiceMultiplayer.IsClientOnly)
                ImmersiveServiceSystem.RefreshLocalConfig();

            DrawTooltip();
        }

        // =====================================================
        // DYNAMIC TOOLTIPS (built only when a value changed, see LiveTip)
        // =====================================================
        private static string Format(string format, params object[] args)
        {
            try { return string.Format(format, args); }
            catch (FormatException) { return format; }
        }

        private string TipParallel()
        {
            // three modules of 60 s each with the current limit
            int slots = Mathf.Clamp(MaxParallelModules, 1, 8);
            int rounds = Mathf.CeilToInt(3f / slots);
            string total = ImmersiveServiceSystem.FormatTime(rounds * 60f);

            return Format(UiText.FmtMaxParallel, MaxParallelModules, total);
        }

        /// <summary>Tooltip of the BE2 battery capacity, calculated with the current values.</summary>
        private string TipBe2Capacity()
        {
            int capacity = Mathf.RoundToInt(Be2BatteryCapacity);
            float minutes = capacity * Mathf.Max(0f, SecondsElectric) / 60f;

            return Format(UiText.FmtBe2Capacity, capacity, minutes.ToString("0.#"), SecondsElectric.ToString("0.##"));
        }

        private string TipSeconds(ResourceType type, string label, float secondsPerUnit)
        {
            string unitText;
            float exampleA;
            float exampleB;

            switch (type)
            {
                case ResourceType.Car_DMG:
                case ResourceType.Wheels_DMG:
                case ResourceType.MechanicalPowertrain_DMG:
                case ResourceType.ElectricalPowertrain_DMG:
                    unitText = UiText.UnitPercent;
                    exampleA = 4.04f;
                    exampleB = 50f;
                    break;
                case ResourceType.Fuel:
                    unitText = UiText.UnitLitre;
                    exampleA = 100f;
                    exampleB = 1000f;
                    break;
                case ResourceType.Oil:
                    unitText = UiText.UnitLitre;
                    exampleA = 10f;
                    exampleB = 100f;
                    break;
                case ResourceType.ElectricCharge:
                    // BE2 battery: half and full charge (default 25 units)
                    unitText = UiText.UnitGeneric;
                    exampleA = Mathf.Round(Be2BatteryCapacity / 2f);
                    exampleB = Mathf.Round(Be2BatteryCapacity);
                    break;
                default:
                    unitText = UiText.UnitGeneric;
                    exampleA = 10f;
                    exampleB = 100f;
                    break;
            }

            return Format(
                UiText.FmtSeconds,
                label,
                unitText,
                secondsPerUnit.ToString("0.###"),
                exampleA.ToString("0.##"),
                ImmersiveServiceSystem.FormatTime(exampleA * secondsPerUnit),
                exampleB.ToString("0.##"),
                ImmersiveServiceSystem.FormatTime(exampleB * secondsPerUnit));
        }

        // =====================================================
        // GUI HELPERS (same pattern as LongerLoadingDelay)
        // =====================================================
        private static void EnsureStyles()
        {
            if (tipStyle == null)
            {
                tipStyle = new GUIStyle(GUI.skin.label);
                tipStyle.fontStyle = FontStyle.Bold;
                tipStyle.normal.textColor = new Color(1f, 0.8f, 0.3f);
            }

            if (headerStyle == null)
            {
                headerStyle = new GUIStyle(GUI.skin.label);
                headerStyle.fontStyle = FontStyle.Bold;
            }
        }

        private static void Tip(string tip)
        {
            tipContent.tooltip = tip;
            GUILayout.Label(tipContent, tipStyle, GUILayout.ExpandWidth(false));
        }

        private static bool Toggle(bool value, string label, string tip)
        {
            GUILayout.BeginHorizontal();
            bool result = GUILayout.Toggle(value, " " + label, GUILayout.ExpandWidth(false));
            Tip(tip);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            return result;
        }

        /// <summary>Small toggle at the right border (debug options and the debug master switch).</summary>
        private static bool RightToggle(bool value, string label, string tip)
        {
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            bool result = GUILayout.Toggle(value, " " + label, GUILayout.ExpandWidth(false));
            Tip(tip);
            GUILayout.EndHorizontal();
            return result;
        }

        /// <summary>Label with its "?" directly behind it, in a group of fixed width (sliders line up).</summary>
        private static void LabelWithTip(string label, string tip)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(LabelWidth));
            GUILayout.Label(label, GUILayout.ExpandWidth(false));
            Tip(tip);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private const float LabelWidth = 400f;

        private static int IntSlider(string label, int value, int min, int max, string tip)
        {
            GUILayout.BeginHorizontal();
            LabelWithTip(label, tip);
            float raw = GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(220f));
            int result = Mathf.Clamp(Mathf.RoundToInt(raw), min, max);
            GUILayout.Label(result.ToString(), GUILayout.Width(60f));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            return result;
        }

        private static float FactorSlider(string label, float value, float min, float max, string tip)
        {
            GUILayout.BeginHorizontal();
            LabelWithTip(label, tip);
            float raw = GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(220f));
            float result = Mathf.Clamp(Mathf.Round(raw * 20f) / 20f, min, max);
            GUILayout.Label("× " + result.ToString("0.00"), GUILayout.Width(60f));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            return result;
        }

        private float SecondsSlider(ResourceType type, string label, LiveTip tip, float value, float max, float step)
        {
            // tooltip calculated with the current value; the electric charge also depends on the BE2 capacity
            float extra = type == ResourceType.ElectricCharge ? Mathf.Round(Be2BatteryCapacity) : 0f;

            if (tip.Changed(value, extra))
                tip.Text = TipSeconds(type, label, value);

            GUILayout.BeginHorizontal();
            LabelWithTip("   " + label, tip.Text);
            float raw = GUILayout.HorizontalSlider(value, 0f, max, GUILayout.Width(220f));
            float result = Mathf.Clamp(Mathf.Round(raw / step) * step, 0f, max);
            GUILayout.Label(result.ToString("0.##") + " " + UiText.UnitSeconds, GUILayout.Width(110f));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            return result;
        }

        /// <summary>
        /// The tooltip is NOT drawn here: inside the UMM window it would be cut off at the window border and covered
        /// by the UMM controls. Text and mouse position (screen) go to an own overlay that is drawn on top of
        /// everything and stays inside the screen.
        /// </summary>
        private static Rect settingsArea;

        /// <summary>First call in Draw: remembers position and width of the settings area (screen coordinates).</summary>
        private static void CaptureArea()
        {
            Rect r = GUILayoutUtility.GetRect(0f, 0f, GUILayout.ExpandWidth(true));

            if (Event.current.type != EventType.Repaint)
                return;

            Vector2 topLeft = GUIUtility.GUIToScreenPoint(new Vector2(r.x, r.y));
            settingsArea = new Rect(topLeft.x, topLeft.y, r.width, Mathf.Max(0f, Screen.height - topLeft.y));
        }

        private static void DrawTooltip()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            string tooltip = GUI.tooltip;

            if (!string.IsNullOrEmpty(tooltip))
                SettingsTooltipOverlay.Show(tooltip, GUIUtility.GUIToScreenPoint(Event.current.mousePosition), settingsArea, GUI.matrix, GUI.skin);

            // otherwise UMM shows it a second time
            GUI.tooltip = string.Empty;
        }
    }

    public static class Main
    {
        private static Harmony? harmony;
        private static UnityModManager.ModEntry? modEntry;

        public static Settings Settings { get; private set; } = new Settings();

        public static string ModId => modEntry != null ? modEntry.Info.Id : "TrainServiceRework";
        public static string ModPath => modEntry != null ? modEntry.Path : string.Empty;

        public static bool Load(UnityModManager.ModEntry entry)
        {
            modEntry = entry;

            try
            {
                Settings loaded = UnityModManager.ModSettings.Load<Settings>(entry);
                Settings = loaded ?? new Settings();
                MigrateSettings(Settings);
                Settings.Save(entry);

                // own log file first, so everything after this is in it
                ModLog.SetEnabled(Settings.OwnLogFile);
                LogInfo($"TrainServiceRework {entry.Info.Version} loading");

                // translations: lang\*.json once, game language once, then only the I2 event
                Loc.Init(entry.Path);
                UiText.Build();
                Loc.LanguageChanged -= UiText.Build;
                Loc.LanguageChanged += UiText.Build;
                TrainServiceReworkTranslations.Initialize();

                // own licenses (maintenance) – before a savegame is loaded
                MaintenanceLicenses.Register();

                // PatchAll exactly once (UMM can call Load again when the mod is toggled)
                if (harmony == null)
                {
                    harmony = new Harmony(entry.Info.Id);
                    harmony.PatchAll();
                }

                // Immersive Service runtime + optional multiplayer bridge.
                ImmersiveServiceSystem.CreateRunner();

                // Multiplayer only after all mods are loaded (load order not guaranteed)
                entry.OnLateUpdate -= LateInit;
                entry.OnLateUpdate += LateInit;

                entry.OnGUI = OnGUI;
                entry.OnSaveGUI = OnSaveGUI;
                entry.OnUnload = OnUnload;

                LogInfo("mod loaded successfully" + (Settings.EnableLogs ? " (debug logs on)" : string.Empty));
                return true;
            }
            catch (Exception ex)
            {
                LogError("mod failed to load: " + ex);
                return false;
            }
        }

        private static bool OnUnload(UnityModManager.ModEntry entry)
        {
            Loc.LanguageChanged -= UiText.Build;
            Loc.Shutdown();

            harmony?.UnpatchAll(entry.Info.Id);
            harmony = null;
            ImmersiveServiceSystem.DestroyRunner();

            LogInfo("mod unloaded");
            ModLog.Close();
            return true;
        }

        /// <summary>
        /// Old settings files:
        /// v1 → v2: the old default of the battery charging time (1 s per unit) becomes the new one (15 s per unit).
        /// v2 → v3: debug logs and own log file are on by default (Grundregeln) – switched on once.
        /// v3 → v4: special vehicle payment factor default ×3 (range ×2 – ×5).
        /// A value the player changed himself afterwards stays.
        /// </summary>
        private static void MigrateSettings(Settings settings)
        {
            if (settings.SettingsVersion < 2)
            {
                if (Mathf.Approximately(settings.SecondsElectric, 1f))
                    settings.SecondsElectric = 15f;

                settings.SettingsVersion = 2;
            }

            if (settings.SettingsVersion < 3)
            {
                settings.EnableLogs = true;
                settings.OwnLogFile = true;
                settings.SettingsVersion = 3;
            }

            // v3 → v4: special vehicle payment factor ×2 – ×5, default ×3 (old default ×2 and values below ×2 → ×3)
            if (settings.SettingsVersion < 4)
            {
                if (settings.SpecialVehiclePayFactor <= 2f)
                    settings.SpecialVehiclePayFactor = 3f;

                settings.SettingsVersion = 4;
            }
        }

        /// <summary>true after the first frame: all mods are loaded (optional compatibility is checked once then).</summary>
        public static bool AllModsLoaded { get; private set; }

        private static void LateInit(UnityModManager.ModEntry entry, float dt)
        {
            entry.OnLateUpdate -= LateInit;
            AllModsLoaded = true;
            ImmersiveServiceMultiplayer.Init(entry);

            // optional old Persistent Jobs compatibility (checked once)
            PersistentJobsDamageCompatibility.TryPatch();

            // optional PersistentJobsRework hooks for the damaged car jobs (after all mods are loaded)
            DamagedJobsPersistentJobsCompat.TryPatch();
        }

        private static void OnGUI(UnityModManager.ModEntry entry)
        {
            Settings.Draw(entry);
        }

        private static void OnSaveGUI(UnityModManager.ModEntry entry)
        {
            // only the local settings – values of a host are never in Settings (see ImmersiveServiceSystem.ApplyHostConfig)
            Settings.Save(entry);
            ImmersiveServiceSystem.RefreshLocalConfig();
            ImmersiveServiceMultiplayer.BroadcastConfig();
        }

        // =====================================================
        // LOGGING: Player.log + own log file (Settings.OwnLogFile)
        // =====================================================

        /// <summary>Debug message – only with "Debug logs" on.</summary>
        public static void Log(string message)
        {
            if (!Settings.EnableLogs)
                return;

            Debug.Log("[TrainServiceRework] " + message);
            ModLog.Write(string.Empty, message);
        }

        /// <summary>Important message (start, version) – always.</summary>
        public static void LogInfo(string message)
        {
            Debug.Log("[TrainServiceRework] " + message);
            ModLog.Write(string.Empty, message);
        }

        public static void LogWarning(string message)
        {
            Debug.LogWarning("[TrainServiceRework] " + message);
            ModLog.Write("WARNING: ", message);
        }

        public static void LogError(string message)
        {
            Debug.LogError("[TrainServiceRework] " + message);
            ModLog.Write("ERROR: ", message);
        }
    }

    // =========================================================
    // SETTINGS TOOLTIP OVERLAY (same as CareerRework)
    // Own window on top of the UMM window (nothing of UMM is drawn over it), opaque, width based on the settings area
    // (45 %, min 320, max 560), always inside the UMM window, never under the mouse pointer.
    // =========================================================
    public class SettingsTooltipOverlay : MonoBehaviour
    {
        private const int WindowId = 0x7A51_0187;
        private const float Gap = 16f;

        private static readonly System.Reflection.FieldInfo? ummWindowRectField =
            AccessTools.Field(typeof(UnityModManager.UI), "mWindowRect");

        private static SettingsTooltipOverlay? instance;
        private static string text = string.Empty;
        private static Vector2 mouse;
        private static Rect area;
        private static Matrix4x4 matrix = Matrix4x4.identity;
        private static GUISkin? skin;
        private static int shownFrame = -10;

        private GUIStyle? labelStyle;
        private readonly GUIContent content = new GUIContent();
        private Rect rect;

        public static void Show(string tooltip, Vector2 screenMouse, Rect settingsArea, Matrix4x4 guiMatrix, GUISkin guiSkin)
        {
            text = tooltip;
            mouse = screenMouse;
            area = settingsArea;
            matrix = guiMatrix;
            skin = guiSkin;
            shownFrame = Time.frameCount;

            if (instance == null)
            {
                GameObject go = new GameObject("[TrainServiceRework] SettingsTooltip");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<SettingsTooltipOverlay>();
            }
        }

        /// <summary>Window of the mod manager (GUI coordinates of UMM), whole screen as fallback.</summary>
        private static Rect Bounds()
        {
            Rect screen = new Rect(0f, 0f, Screen.width, Screen.height);

            try
            {
                if (ummWindowRectField != null && UnityModManager.UI.Instance != null &&
                    ummWindowRectField.GetValue(UnityModManager.UI.Instance) is Rect window && window.width > 50f && window.height > 50f)
                    return window;
            }
            catch (Exception)
            {
                // fallback below
            }

            return screen;
        }

        private void OnGUI()
        {
            // only while the settings report a tooltip (current or last frame)
            if (string.IsNullOrEmpty(text) || Time.frameCount - shownFrame > 1)
                return;

            Matrix4x4 oldMatrix = GUI.matrix;
            GUISkin oldSkin = GUI.skin;

            GUI.matrix = matrix;

            if (skin != null)
                GUI.skin = skin;

            GUI.depth = -10000;

            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label)
                {
                    wordWrap = true,
                    richText = true,
                    padding = new RectOffset(10, 10, 8, 8)
                };
                labelStyle.normal.textColor = Color.white;
            }

            content.text = text;

            Rect bounds = Bounds();

            // settings area inside the UMM window
            Rect inner = area.width > 50f ? area : bounds;
            float left = Mathf.Max(inner.xMin, bounds.xMin + 4f);
            float right = Mathf.Min(inner.xMax, bounds.xMax - 4f);
            float top = bounds.yMin + 4f;
            float bottom = bounds.yMax - 4f;
            float space = Mathf.Max(100f, right - left);

            float width = Mathf.Min(Mathf.Clamp(space * 0.45f, 320f, 560f), space);
            float height = Mathf.Min(labelStyle.CalcHeight(content, width), bottom - top);

            // horizontal: left of the mouse, otherwise right, otherwise clamped
            float x = mouse.x - Gap - width;

            if (x < left)
                x = mouse.x + Gap;

            if (x + width > right)
                x = Mathf.Clamp(mouse.x - width / 2f, left, right - width);

            // vertical: below the mouse, otherwise above
            float y = mouse.y + Gap;

            if (y + height > bottom)
                y = mouse.y - Gap - height;

            y = Mathf.Clamp(y, top, Mathf.Max(top, bottom - height));

            // never under the mouse pointer (clamped horizontally): move it below or above the pointer
            Rect candidate = new Rect(x, y, width, height);

            if (candidate.Contains(mouse))
                y = mouse.y + Gap + height <= bottom ? mouse.y + Gap : Mathf.Max(top, mouse.y - Gap - height);

            rect = new Rect(x, y, width, height);

            GUI.Window(WindowId, rect, DrawWindow, GUIContent.none, GUIStyle.none);
            GUI.BringWindowToFront(WindowId);

            GUI.matrix = oldMatrix;
            GUI.skin = oldSkin;
        }

        private void DrawWindow(int id)
        {
            Rect local = new Rect(0f, 0f, rect.width, rect.height);
            Color oldColor = GUI.color;

            // opaque background – nothing of the mod manager shines through
            GUI.color = new Color(0.08f, 0.08f, 0.08f, 1f);
            GUI.DrawTexture(local, Texture2D.whiteTexture);

            GUI.color = new Color(1f, 0.8f, 0.3f, 1f);
            GUI.DrawTexture(new Rect(0f, 0f, local.width, 2f), Texture2D.whiteTexture);

            GUI.color = oldColor;

            if (labelStyle != null)
                GUI.Label(local, content, labelStyle);
        }
    }
}
