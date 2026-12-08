using Barotrauma.Items.Components;
using Barotrauma.Sounds;
using HarmonyLib;

namespace PatchedForPatch
{
    public partial class Plugin : IAssemblyPlugin
    {
        // These are automatically assigned by the plugin service after the Constructor is called
        public IConfigService ConfigService { get; set; }
        public IPluginManagementService PluginService { get; set; }
        public ILoggerService LoggerService { get; set; }
        public static Dictionary<UInt16, float> _itemValues = new Dictionary<UInt16, float>();
        private Harmony _harmony;
        public static Sound mySound;
        public static string ModPath;
        
        public void Initialize()
        {
            var pkgs = ContentPackageManager.EnabledPackages.All;
            foreach (var pkg in pkgs)
            {
                if (pkg.Name.Equals("PatchedForPatch", System.StringComparison.OrdinalIgnoreCase))
                {
                    ModPath = pkg.Dir;
                    LuaCsLogger.Log($"Found package {pkg.Index} | {ModPath}");
                    break;
                }
            }

            if (ModPath == "")
            {
                LuaCsLogger.LogError($"Couldn't find package");
                return;
            }
            string soundPath = Path.Combine(Plugin.ModPath, "Sounds", "Beep.ogg");
            mySound = GameMain.SoundManager.LoadSound(soundPath);
            // When your plugin is loading, use this instead of the constructor for code relying on
            // the services above.
            // Put any code here that does not rely on other plugins.
            _harmony = new Harmony("idinahui");
            _harmony.PatchAll();
            LoggerService.Log($"Patched");
        }

        public void OnLoadCompleted()
        {
            // After all plugins have loaded
            // Put code that interacts with other plugins here.
        }

        public void PreInitPatching()
        {
            //Called right after the constructor
        }

        public void Dispose()
        {
            // Cleanup your plugin!
            _harmony.UnpatchSelf();
            _itemValues?.Clear();
            LuaCsLogger.Log("Unpatched");
        }
    }
}
