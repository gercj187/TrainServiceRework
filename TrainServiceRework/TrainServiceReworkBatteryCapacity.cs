// File: TrainServiceReworkBatteryCapacity.cs
//
// Battery capacity of the BE2 (LocoMicroshunter).
// Vanilla: 360 units – far too much compared with the DBE4 hybrid (50 units at ~7x the power).
// Default here: 25 units (setting, host decides in multiplayer).
//
// How:
//  • the ResourceContainerDefinition "batteryCharge" in the BE2 prefab gets the new capacity
//    (every BE2 spawned or loaded afterwards is built with it)
//  • BE2s that already exist get the new capacity on their live resource container, and a charge above the
//    capacity is cut down to it (old savegames with up to 360 units)
//
// The battery is found by its ID "batteryCharge" (whatever the class is called) and changed by reflection; what was
// found is logged once, so a game update can not break the mod's loading.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using DV;
using DV.ThingTypes;
using UnityEngine;

namespace TrainServiceRework
{
    public static class Be2BatteryCapacity
    {
        public const float VanillaCapacity = 360f;
        public const float MinCapacity = 5f;
        public const string BatteryId = "batteryCharge";

        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;


        // original values of the prefab definitions (to go back when the setting changes)
        private static readonly Dictionary<UnityEngine.Object, float[]> originals = new Dictionary<UnityEngine.Object, float[]>();

        private static float applied = -1f;
        private static bool spawnHooked;

        public static bool IsBe2(TrainCar? car)
        {
            return car != null && car.carLivery != null && IsBe2Livery(car.carLivery.id, car.carLivery.parentType?.id);
        }

        private static bool IsBe2Livery(string? liveryId, string? typeId)
        {
            return (liveryId != null && liveryId.IndexOf("Microshunter", StringComparison.OrdinalIgnoreCase) >= 0) ||
                   (typeId != null && typeId.IndexOf("Microshunter", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>Capacity of the active config (local setting, or the host's in multiplayer).</summary>
        public static float Target => Mathf.Clamp(ImmersiveServiceSystem.Config.Be2BatteryCapacity, MinCapacity, VanillaCapacity);

        private static float nextTick;

        /// <summary>
        /// Called every frame by the service runner (cheap): hooks the car spawner once it exists and applies the
        /// capacity whenever the active config changes (local setting, host settings received / left).
        /// </summary>
        public static void Tick()
        {
            if (Time.unscaledTime < nextTick)
                return;

            nextTick = Time.unscaledTime + 1f;

            HookSpawns();

            if (!Mathf.Approximately(Target, applied))
                Apply();
        }

        /// <summary>Applies the capacity of the active config.</summary>
        private static void Apply()
        {
            float target = Target;

            try
            {
                // prefabs not available yet: try again on the next tick
                if (ApplyToPrefabs(target) == 0)
                    return;

                foreach (TrainCar car in UnityEngine.Object.FindObjectsOfType<TrainCar>())
                {
                    if (IsBe2(car))
                        ApplyToCar(car, target);
                }

                applied = target;
                Main.Log($"BE2 BATTERY -> capacity {target:0.#} units");
            }
            catch (Exception ex)
            {
                Main.LogError("BE2 BATTERY -> applying the capacity failed: " + ex);
            }
        }

        // ---------------------------------------------------------------- prefab

        private static bool prefabFound;
        private static bool prefabReported;

        /// <summary>
        /// Every component of the BE2 prefab whose ID is "batteryCharge" (whatever its class is called): its float
        /// fields named like "capacity" get the new capacity, those named like "default"/"initial" the start charge.
        /// </summary>
        private static int ApplyToPrefabs(float target)
        {
            int count = 0;

            if (Globals.G == null || Globals.G.Types == null || Globals.G.Types.Liveries == null)
                return 0;

            bool vanilla = Mathf.Approximately(target, VanillaCapacity);

            foreach (TrainCarLivery livery in Globals.G.Types.Liveries)
            {
                if (livery == null || livery.prefab == null || !IsBe2Livery(livery.id, livery.parentType?.id))
                    continue;

                List<string> ids = new List<string>();

                foreach (Component comp in livery.prefab.GetComponentsInChildren<Component>(true))
                {
                    if (comp == null)
                        continue;

                    string? id = ReadId(comp);

                    if (id != null && ids.Count < 40)
                        ids.Add(id + " (" + comp.GetType().Name + ")");

                    if (!string.Equals(id, BatteryId, StringComparison.Ordinal))
                        continue;

                    List<FieldInfo> capacityFields = new List<FieldInfo>();
                    List<FieldInfo> defaultFields = new List<FieldInfo>();

                    for (Type? t = comp.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                    {
                        foreach (FieldInfo field in t.GetFields(Flags | BindingFlags.DeclaredOnly))
                        {
                            if (field.FieldType != typeof(float) || field.IsLiteral)
                                continue;

                            string name = field.Name.ToLowerInvariant();

                            if (name.Contains("capacity"))
                                capacityFields.Add(field);
                            else if (name.Contains("default") || name.Contains("initial") || name.Contains("start"))
                                defaultFields.Add(field);
                        }
                    }

                    if (!prefabReported)
                    {
                        // once, visible without debug logs: what was found (helps when a game update changes it)
                        Debug.Log($"[TrainServiceRework] BE2 BATTERY -> {livery.id}: {comp.GetType().FullName} on '{comp.gameObject.name}', " +
                                  $"capacity fields [{string.Join(", ", capacityFields.ConvertAll(f => f.Name + "=" + f.GetValue(comp)))}], " +
                                  $"start fields [{string.Join(", ", defaultFields.ConvertAll(f => f.Name + "=" + f.GetValue(comp)))}]");
                    }

                    if (capacityFields.Count == 0)
                        continue;

                    if (!originals.TryGetValue(comp, out float[] original))
                    {
                        original = new float[capacityFields.Count + defaultFields.Count];

                        for (int i = 0; i < capacityFields.Count; i++)
                            original[i] = (float)capacityFields[i].GetValue(comp);

                        for (int i = 0; i < defaultFields.Count; i++)
                            original[capacityFields.Count + i] = (float)defaultFields[i].GetValue(comp);

                        originals[comp] = original;
                    }

                    float vanillaCapacity = original[0] > 0f ? original[0] : VanillaCapacity;

                    for (int i = 0; i < capacityFields.Count; i++)
                        capacityFields[i].SetValue(comp, vanilla ? original[i] : target);

                    // a new BE2 comes with the same share of charge as in vanilla (normally full)
                    for (int i = 0; i < defaultFields.Count; i++)
                    {
                        float vanillaStart = original[capacityFields.Count + i];
                        float share = Mathf.Clamp01(vanillaStart / vanillaCapacity);
                        defaultFields[i].SetValue(comp, vanilla ? vanillaStart : target * share);
                    }

                    count++;
                    Main.Log($"BE2 BATTERY -> prefab {livery.id}: {vanillaCapacity:0.#} -> {(vanilla ? vanillaCapacity : target):0.#} units");
                }

                if (count == 0 && !prefabReported)
                    Main.LogWarning($"BE2 BATTERY -> {livery.id}: no '{BatteryId}' component with a capacity field in the prefab. IDs found: " +
                                    (ids.Count > 0 ? string.Join(", ", ids) : "none"));
            }

            if (count > 0)
                prefabFound = true;

            prefabReported = true;
            return count;
        }

        private static bool IsBattery(Component def)
        {
            string? id = ReadId(def);
            return string.Equals(id, BatteryId, StringComparison.Ordinal);
        }

        private static string? ReadId(object obj)
        {
            Type type = obj.GetType();

            for (Type? t = type; t != null; t = t.BaseType)
            {
                FieldInfo? field = t.GetField("ID", Flags) ?? t.GetField("id", Flags);

                if (field != null && field.FieldType == typeof(string))
                    return field.GetValue(obj) as string;

                PropertyInfo? property = t.GetProperty("ID", Flags) ?? t.GetProperty("Id", Flags);

                if (property != null && property.PropertyType == typeof(string) && property.GetIndexParameters().Length == 0)
                    return property.GetValue(obj) as string;
            }

            return null;
        }

        // ---------------------------------------------------------------- live cars

        private static void HookSpawns()
        {
            if (spawnHooked || CarSpawner.Instance == null)
                return;

            spawnHooked = true;
            CarSpawner.Instance.CarSpawned += OnCarSpawned;
        }

        private static void OnCarSpawned(TrainCar car)
        {
            if (!IsBe2(car))
                return;

            // the saved battery charge is written after spawning: check again a little later
            ImmersiveServiceSystem.RunLater(ClampLater(car));
        }

        private static IEnumerator ClampLater(TrainCar car)
        {
            yield return new WaitForSeconds(1f);

            if (car != null)
                ApplyToCar(car, Target);

            yield return new WaitForSeconds(4f);

            if (car != null)
                ApplyToCar(car, Target);
        }

        /// <summary>Sets the capacity of the live battery container and cuts a charge above it.</summary>
        private static bool liveWarned;

        private static void ApplyToCar(TrainCar car, float target)
        {
            // only together with the capacity (never cut the charge while the capacity stays 360)
            if (!prefabFound)
                return;

            try
            {
                object? flow = SimFlow(car);

                if (flow == null)
                    return;

                bool vanilla = Mathf.Approximately(target, VanillaCapacity);
                float capacity = vanilla ? VanillaCapacity : target;

                object? container = FindComponent(flow, BatteryId);
                bool capacitySet = false;

                if (container != null)
                {
                    for (Type? t = container.GetType(); t != null; t = t.BaseType)
                    {
                        FieldInfo? field = t.GetField("capacity", Flags | BindingFlags.DeclaredOnly);

                        if (field != null && field.FieldType == typeof(float))
                        {
                            field.SetValue(container, capacity);
                            capacitySet = true;
                            break;
                        }
                    }
                }

                if (!capacitySet && !liveWarned)
                {
                    liveWarned = true;
                    Main.LogWarning(container == null
                        ? $"BE2 BATTERY -> {car.ID}: live battery container not found in {flow.GetType().FullName}"
                        : $"BE2 BATTERY -> {car.ID}: no capacity field in {container.GetType().FullName}: " +
                          string.Join(", ", Array.ConvertAll(container.GetType().GetFields(Flags), f => f.FieldType.Name + " " + f.Name)));
                }

                // charge above the capacity (old savegame): cut down
                object? amount = GetPort(flow, BatteryId + ".AMOUNT");

                if (amount != null)
                {
                    PropertyInfo? valueProperty = amount.GetType().GetProperty("Value", Flags);

                    if (valueProperty != null && valueProperty.CanWrite && valueProperty.GetValue(amount) is float value && value > capacity)
                    {
                        valueProperty.SetValue(amount, capacity);
                        Main.Log($"BE2 BATTERY -> {car.ID}: charge {value:0.#} cut to {capacity:0.#} units");
                    }
                }
            }
            catch (Exception ex)
            {
                Main.LogWarning($"BE2 BATTERY -> {car?.ID}: {ex.Message}");
            }
        }

        private static object? SimFlow(TrainCar car)
        {
            object? controller = car.GetComponent("SimController") ?? (object?)ReadMember(car, "SimController");

            if (controller == null)
                return null;

            return ReadMember(controller, "simFlow") ?? ReadMember(controller, "SimFlow");
        }

        private static object? ReadMember(object obj, string name)
        {
            for (Type? t = obj.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo? field = t.GetField(name, Flags | BindingFlags.DeclaredOnly);

                if (field != null)
                    return field.GetValue(obj);

                PropertyInfo? property = t.GetProperty(name, Flags | BindingFlags.DeclaredOnly);

                if (property != null && property.GetIndexParameters().Length == 0)
                    return property.GetValue(obj);
            }

            return null;
        }

        /// <summary>Sim component with this ID (searches every collection field of the simulation flow).</summary>
        private static object? FindComponent(object flow, string id)
        {
            for (Type? t = flow.GetType(); t != null; t = t.BaseType)
            {
                foreach (FieldInfo field in t.GetFields(Flags | BindingFlags.DeclaredOnly))
                {
                    if (field.FieldType == typeof(string) || !typeof(IEnumerable).IsAssignableFrom(field.FieldType))
                        continue;

                    if (!(field.GetValue(flow) is IEnumerable items))
                        continue;

                    foreach (object item in items)
                    {
                        object? candidate = item;

                        // dictionaries: look at the value
                        if (candidate != null && candidate.GetType().IsGenericType &&
                            candidate.GetType().GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
                            candidate = candidate.GetType().GetProperty("Value")?.GetValue(candidate);

                        if (candidate != null && !(candidate is string) && string.Equals(ReadId(candidate), id, StringComparison.Ordinal) &&
                            candidate.GetType().Name.IndexOf("Resource", StringComparison.OrdinalIgnoreCase) >= 0)
                            return candidate;
                    }
                }
            }

            return null;
        }

        private static object? GetPort(object flow, string fullId)
        {
            foreach (MethodInfo method in flow.GetType().GetMethods(Flags))
            {
                if (method.Name != "TryGetPort")
                    continue;

                ParameterInfo[] parameters = method.GetParameters();

                if (parameters.Length < 2 || parameters[0].ParameterType != typeof(string) || !parameters[1].IsOut)
                    continue;

                object?[] args = new object?[parameters.Length];
                args[0] = fullId;

                for (int i = 2; i < parameters.Length; i++)
                    args[i] = parameters[i].HasDefaultValue ? parameters[i].DefaultValue : null;

                if (method.Invoke(flow, args) is bool ok && ok)
                    return args[1];
            }

            return null;
        }
    }
}
