using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace FlashlightTweaks
{
    /// <summary>
    /// The experimental flashlight settings from Amands's Graphics, on their own: a range
    /// multiplier and a volumetric beam extinction value for the lights on your own weapon.
    ///
    /// Nothing else from Amands's Graphics is included. The work happens in
    /// <see cref="FlashlightPatch"/>.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class FlashlightTweaksPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.mybutthasarash.flashlighttweaks";
        public const string PluginName = "Flashlight Tweaks";

        /// <summary>Must match the csproj's Version. Two places, and they have to agree.</summary>
        public const string PluginVersion = "1.0.0";

        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<float> RangeMultiplier;
        internal static ConfigEntry<float> ExtinctionCoef;

        private void Awake()
        {
            Log = Logger;

            // Names, defaults and limits are the ones Amands's Graphics uses.
            Enabled = Config.Bind(
                "Flashlight",
                "Enabled",
                true,
                new ConfigDescription(
                    "Apply the settings below to the lights on your weapon. Off: stock flashlights.",
                    null,
                    new ConfigurationManagerAttributes { Order = 3 }));

            RangeMultiplier = Config.Bind(
                "Flashlight",
                "Flashlight Range",
                2f,
                new ConfigDescription(
                    "Flashlights range multiplier",
                    new AcceptableValueRange<float>(0.5f, 4f),
                    new ConfigurationManagerAttributes { Order = 2 }));

            ExtinctionCoef = Config.Bind(
                "Flashlight",
                "Flashlight ExtinctionCoef",
                0.2f,
                new ConfigDescription(
                    "Volumetric extinction coefficient",
                    new AcceptableValueRange<float>(0.001f, 1f),
                    new ConfigurationManagerAttributes { Order = 1 }));

            Enabled.SettingChanged += (_, _) => FlashlightPatch.ApplyToRegistered();
            RangeMultiplier.SettingChanged += (_, _) => FlashlightPatch.ApplyToRegistered();
            ExtinctionCoef.SettingChanged += (_, _) => FlashlightPatch.ApplyToRegistered();

            new Harmony(PluginGuid).PatchAll(typeof(FlashlightPatch));
            Log.LogInfo($"{PluginName} {PluginVersion} loaded");
        }
    }
}
