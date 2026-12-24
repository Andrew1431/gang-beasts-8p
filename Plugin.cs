using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;

namespace GangBeasts8P
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BasePlugin
    {
        public const string PluginGuid = "com.andrew1431.gangbeasts8p";
        public const string PluginName = "Gang Beasts 8P";
        public const string PluginVersion = "1.0.0";

        internal static ManualLogSource Logger;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> VerboseLogging;

        public override void Load()
        {
            Logger = Log;
            Enabled = Config.Bind("General", "Enabled", true,
                "Read controllers through Windows.Gaming.Input so more than four Xbox controllers work.");
            VerboseLogging = Config.Bind("General", "VerboseLogging", false,
                "Log controller and player-slot status every few seconds.");

            ConfigEntry<bool> rumble = Config.Bind("General", "Rumble", true,
                "Forward the game's controller vibration to the real controllers. Needs a restart.");

            ClassInjector.RegisterTypeInIl2Cpp<PadManager>();
            AddComponent<PadManager>();
            if (Enabled.Value && rumble.Value)
            {
                try
                {
                    new HarmonyLib.Harmony(PluginGuid).PatchAll(typeof(Rumble));
                }
                catch (System.Exception e)
                {
                    Log.LogError("Rumble hooks not installed; controllers work without vibration. " + e);
                }
            }
            Log.LogInfo(PluginName + " " + PluginVersion + " loaded");
        }
    }
}
