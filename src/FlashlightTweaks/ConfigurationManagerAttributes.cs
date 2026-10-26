namespace FlashlightTweaks
{
    /// <summary>
    /// Read by name through reflection by the F12 configuration manager; only the field used
    /// here is declared. See https://github.com/BepInEx/BepInEx.ConfigurationManager
    /// </summary>
#pragma warning disable 0169, 0414, 0649
    internal sealed class ConfigurationManagerAttributes
    {
        public int? Order;
    }
#pragma warning restore 0169, 0414, 0649
}
