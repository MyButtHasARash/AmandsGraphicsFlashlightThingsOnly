using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Comfort.Common;
using EFT;
using HarmonyLib;
using UnityEngine;

namespace FlashlightTweaks
{
    /// <summary>
    /// Ported from Amands's Graphics (AmandsGraphicsTacticalComboVisualControllerPatch and the
    /// flashlight part of AmandsGraphicsClass.SettingsUpdated), with two fixes:
    /// - the lights field is "_lights" in SPT 4.1.x (Amands 1.8.0 reads the old "light_0",
    ///   so its sliders did nothing);
    /// - the postfix runs last, because other UpdateBeams postfixes (No Barrel Shadow) reset
    ///   light.range and would otherwise undo the multiplier.
    /// Unlike Amands, it does not depend on a graphics-mode toggle: Enabled is the only switch.
    /// </summary>
    [HarmonyPatch(typeof(TacticalComboVisualController), nameof(TacticalComboVisualController.UpdateBeams))]
    internal static class FlashlightPatch
    {
        private static readonly FieldInfo LightsField = AccessTools.Field(typeof(TacticalComboVisualController), "_lights");
        private static readonly int VolumetricLightId = Shader.PropertyToID("_VolumetricLight");

        // Stock range and extinction, recorded the first time each light is seen.
        private static readonly Dictionary<Light, float> registeredLights = new Dictionary<Light, float>();
        private static readonly Dictionary<VolumetricLight, float> registeredVolumetricLights = new Dictionary<VolumetricLight, float>();

        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(TacticalComboVisualController __instance)
        {
            if (!FlashlightTweaksPlugin.Enabled.Value)
            {
                return;
            }

            Player player = Singleton<GameWorld>.Instance?.MainPlayer;
            if (player == null || player.HandsController == null
                || Vector3.Distance(__instance.transform.position, player.Position) >= 5f
                || !__instance.transform.IsChildOf(player.HandsController.WeaponRoot))
            {
                return;
            }

            if (LightsField?.GetValue(__instance) is not Light[] lights)
            {
                return;
            }

            foreach (Light light in lights)
            {
                if (light == null)
                {
                    continue;
                }

                if (!registeredLights.ContainsKey(light))
                {
                    ForgetDestroyed();
                    registeredLights.Add(light, light.range);
                    FlashlightTweaksPlugin.Log.LogInfo($"Flashlight registered: {light.name} base range {light.range}");
                }
                light.range = registeredLights[light] * FlashlightTweaksPlugin.RangeMultiplier.Value;

                VolumetricLight volumetricLight = light.GetComponent<VolumetricLight>();
                if (volumetricLight != null)
                {
                    if (!registeredVolumetricLights.ContainsKey(volumetricLight))
                    {
                        registeredVolumetricLights.Add(volumetricLight, volumetricLight.ExtinctionCoef);
                    }
                    ApplyVolumetric(volumetricLight);
                }
            }
        }

        /// <summary>Re-applies the settings to every light seen so far, or restores stock when disabled.</summary>
        internal static void ApplyToRegistered()
        {
            ForgetDestroyed();
            bool enabled = FlashlightTweaksPlugin.Enabled.Value;

            foreach (KeyValuePair<Light, float> registeredLight in registeredLights)
            {
                registeredLight.Key.range = enabled
                    ? registeredLight.Value * FlashlightTweaksPlugin.RangeMultiplier.Value
                    : registeredLight.Value;
            }

            foreach (KeyValuePair<VolumetricLight, float> registeredVolumetricLight in registeredVolumetricLights)
            {
                VolumetricLight volumetricLight = registeredVolumetricLight.Key;
                if (enabled)
                {
                    ApplyVolumetric(volumetricLight);
                }
                else
                {
                    volumetricLight.ExtinctionCoef = registeredVolumetricLight.Value;
                    // The game's own initializer, so the shader gets stock values back.
                    if (volumetricLight.VolumetricMaterial != null)
                    {
                        volumetricLight.SetDefaultValues();
                    }
                }
            }
        }

        // Same values Amands's Graphics writes, including the range multiplier in the vector's z.
        private static void ApplyVolumetric(VolumetricLight volumetricLight)
        {
            volumetricLight.ExtinctionCoef = FlashlightTweaksPlugin.ExtinctionCoef.Value;
            if (volumetricLight.VolumetricMaterial != null)
            {
                volumetricLight.VolumetricMaterial.SetVector(VolumetricLightId, new Vector4(
                    volumetricLight.ScatteringCoef,
                    volumetricLight.ExtinctionCoef,
                    FlashlightTweaksPlugin.RangeMultiplier.Value,
                    1f - volumetricLight.SkyboxExtinctionCoef));
            }
        }

        // Lights from earlier raids are destroyed Unity objects; drop them so the maps don't grow.
        private static void ForgetDestroyed()
        {
            foreach (Light dead in registeredLights.Keys.Where(l => l == null).ToList())
            {
                registeredLights.Remove(dead);
            }
            foreach (VolumetricLight dead in registeredVolumetricLights.Keys.Where(v => v == null).ToList())
            {
                registeredVolumetricLights.Remove(dead);
            }
        }
    }
}
