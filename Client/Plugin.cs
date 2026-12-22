using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using SPT.Reflection.Patching;
using viniHNS.viniWW2Collection.Patches;

namespace viniHNS.viniWW2Collection
{
    [BepInPlugin("com.vinihns.vinisweaponpack", "Vini's Weapon Pack", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource LogSource;

        // M1 Garand
        public static ConfigEntry<bool> Garand_EjectClip;
        public static ConfigEntry<float> Garand_EjectSpeed;
        public static ConfigEntry<float> Garand_BoltSlamChance;

        private readonly Mp40Reload mp40Reload = new Mp40Reload();

        private void LateUpdate() => mp40Reload.Tick();

        private void Awake()
        {
            LogSource = Logger;

            Garand_EjectClip = Config.Bind(
                "M1 Garand",
                "Eject Empty Clip",
                true,
                new ConfigDescription("The empty en-bloc clip is thrown out of the rifle after the last round and falls to the ground as an item you can pick up again."));

            Garand_EjectSpeed = Config.Bind(
                "M1 Garand",
                "Clip Eject Speed",
                2.6f,
                new ConfigDescription("How hard the empty clip is thrown upwards, in metres per second.",
                new AcceptableValueRange<float>(0.5f, 6f)));

            Garand_BoltSlamChance = Config.Bind(
                "M1 Garand",
                "Bolt Slams Home On Its Own",
                0.3f,
                new ConfigDescription("Chance that, after a reload on an empty rifle, the bolt slams home by itself as soon as the thumb leaves the clip. Otherwise the hand pushes the operating rod forward.",
                new AcceptableValueRange<float>(0f, 1f)));

            Enable(new GarandClipEjectPatch());
            Enable(new GarandClipEjectOnRepairPatch());
            Enable(new GarandBoltOpenOnDrawPatch());
            Enable(new GarandBoltOpenOnIdlePatch());
            Enable(new GarandEmptyClipToGroundPatch());
            Enable(new GarandEmptyClipThrowPatch());
            Enable(new GarandBoltSlamPatch());

            Enable(new KragReloadPatch());
            Enable(new KragClientReloadPatch());
            Enable(new KragIdlePatch());
            Enable(new KragTrayPatch());
            Enable(new KragInspectSlotPatch());
            Enable(new KragModdingSlotPatch());
            Enable(new KragModdingSlotFilterPatch());

            Enable(new JohnsonReloadPatch());
            Enable(new JohnsonClientReloadPatch());
            Enable(new JohnsonIdlePatch());
            Enable(new JohnsonInspectSlotPatch());
            Enable(new JohnsonModdingSlotPatch());
            Enable(new JohnsonModdingSlotFilterPatch());
        }

        private static void Enable(ModulePatch patch)
        {
            try
            {
                patch.Enable();
            }
            catch (Exception ex)
            {
                LogSource.LogError($"Could not enable {patch.GetType().Name}: {ex}");
            }
        }
    }
}
