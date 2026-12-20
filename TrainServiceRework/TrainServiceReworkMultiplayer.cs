// File: TrainServiceReworkMultiplayer.cs
//
// Switch to the multiplayer mod (AMacro dv-multiplayer).
//
// The complete MP code lives in its OWN DLL (TrainServiceRework.Multiplayer.dll), which is only loaded
// when the multiplayer mod is active. Reason: UMM calls Assembly.GetTypes() while loading – if this
// (main) DLL contained types depending on MultiplayerAPI.dll, loading would fail without the multiplayer
// mod installed (ReflectionTypeLoadException, mod doesn't load).
//
// Principle (like dv-multiplayer itself): the host is authoritative. Only the host runs the service jobs,
// saves them and dictates the settings.

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityModManagerNet;

namespace TrainServiceRework
{
    // =========================================================
    // CONTRACT FOR TrainServiceRework.Multiplayer.dll
    // (no MPAPI types here – the main DLL has no dependency on MultiplayerAPI)
    // =========================================================
    public interface IImmersiveServiceMpBridge
    {
        void Init(string modId);
        bool IsClientOnly();
        bool IsInSession();
        void BroadcastConfig();
        void SendState(List<KeyValuePair<string, List<ServiceJobView>>> snapshot);
    }

    // =========================================================
    // LOADER / FACADE
    // =========================================================
    public static class ImmersiveServiceMultiplayer
    {
        private const string BridgeDll = "TrainServiceRework.Multiplayer.dll";
        private const string EntryType = "TrainServiceRework.Multiplayer.Entry";

        private static IImmersiveServiceMpBridge? bridge;
        private static bool initialized;
        private static string modId = "TrainServiceRework";

        /// <summary>Multiplayer mod active and bridge loaded.</summary>
        public static bool Present => bridge != null;

        /// <summary>A multiplayer session is running (host or client).</summary>
        public static bool InSession
        {
            get
            {
                IImmersiveServiceMpBridge? current = bridge;

                if (current == null)
                    return false;

                try
                {
                    return current.IsInSession();
                }
                catch
                {
                    return false;
                }
            }
        }

        /// <summary>Connected but not host → no own service logic, settings hidden.</summary>
        public static bool IsClientOnly
        {
            get
            {
                IImmersiveServiceMpBridge? current = bridge;

                if (current == null)
                    return false;

                try
                {
                    return current.IsClientOnly();
                }
                catch
                {
                    return false;
                }
            }
        }

        /// <summary>Once after all mods are loaded (OnLateUpdate) – load order is not guaranteed.</summary>
        public static void Init(UnityModManager.ModEntry modEntry)
        {
            if (initialized)
                return;

            initialized = true;
            modId = modEntry.Info.Id;

            UnityModManager.ModEntry multiplayer = UnityModManager.FindMod("Multiplayer");
            bool available = multiplayer != null && multiplayer.Enabled && multiplayer.Active;

            Main.LogInfo("Multiplayer available: " + available);

            // without multiplayer the extra DLL is never touched
            if (!available)
                return;

            string path = Path.Combine(modEntry.Path, BridgeDll);

            if (!File.Exists(path))
            {
                Main.LogWarning($"Multiplayer active, but {BridgeDll} is missing – no synchronisation");
                return;
            }

            try
            {
                Assembly assembly = Assembly.LoadFrom(path);
                Type type = assembly.GetType(EntryType, true);
                MethodInfo? init = type.GetMethod("Init", BindingFlags.Public | BindingFlags.Static);

                if (init == null)
                {
                    Main.LogWarning($"{EntryType}.Init() not found – no synchronisation");
                    return;
                }

                // Entry.Init() → Register(new MpBridge())
                init.Invoke(null, null);

                if (bridge == null)
                    Main.LogWarning($"{EntryType}.Init() did not register a bridge – no synchronisation");
            }
            catch (Exception ex)
            {
                bridge = null;
                Main.LogError("MULTIPLAYER -> bridge failed: " + ex);
            }
        }

        /// <summary>Called by TrainServiceRework.Multiplayer.Entry.Init() with its implementation.</summary>
        public static void Register(IImmersiveServiceMpBridge implementation)
        {
            if (implementation == null || bridge != null)
                return;

            try
            {
                implementation.Init(modId);
                bridge = implementation;
                Main.Log("MULTIPLAYER -> detected, immersive service sync active");
            }
            catch (Exception ex)
            {
                bridge = null;
                Main.LogError("MULTIPLAYER -> registering the bridge failed: " + ex);
            }
        }

        public static void BroadcastConfig()
        {
            IImmersiveServiceMpBridge? current = bridge;

            if (current == null)
                return;

            try
            {
                current.BroadcastConfig();
            }
            catch (Exception ex)
            {
                Main.LogWarning("MULTIPLAYER -> sending settings failed: " + ex.Message);
            }
        }

        public static void SendState(List<KeyValuePair<string, List<ServiceJobView>>> snapshot)
        {
            IImmersiveServiceMpBridge? current = bridge;

            if (current == null)
                return;

            try
            {
                current.SendState(snapshot);
            }
            catch (Exception ex)
            {
                Main.LogWarning("MULTIPLAYER -> sending service state failed: " + ex.Message);
            }
        }
    }
}
