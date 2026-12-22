using System;
using System.Linq;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace viniHNS.viniWW2Collection.Patches
{
    /// <summary>
    /// M1 Garand reloaded with an empty clip still in the rifle and a round in the chamber: pulling the operating rod
    /// throws the clip out with the ping, so the old clip goes to the ground instead of the vest.
    /// </summary>
    public class GarandEmptyClipToGroundPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.ReloadExternalMagResult), "Run");
        }

        [PatchPrefix]
        private static void Prefix(Weapon weapon, ref ItemAddress vestTargetAddress)
        {
            try
            {
                if (vestTargetAddress == null || !Plugin.Garand_EjectClip.Value || !Garand.Is(weapon))
                {
                    return;
                }

                Magazine clip = weapon.GetCurrentMagazine();
                if (clip != null && clip.Count == 0)
                {
                    vestTargetAddress = null;
                }
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Garand empty clip reload failed: {ex}");
            }
        }
    }

    /// <summary>
    /// The empty clip leaves the rifle in the middle of its flight out of the receiver: it carries on as a real item
    /// thrown upwards, the same way as after the last round, instead of dropping straight down from the rifle.
    /// </summary>
    public class GarandEmptyClipThrowPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.ReloadExternalMagOperation), "DropMod");
        }

        [PatchPrefix]
        private static bool Prefix(Player.FirearmController.ReloadExternalMagOperation __instance, Item droppedMod, EWeaponModType modType)
        {
            try
            {
                Player player = __instance.Player;
                if (modType != EWeaponModType.mod_magazine || !Plugin.Garand_EjectClip.Value || player == null || !player.IsYourPlayer
                    || !Garand.Is(__instance.Weapon) || !(droppedMod is Magazine clip) || clip.Count != 0)
                {
                    return true;
                }

                GarandClip.Throw(player, clip, GarandClip.Aim(__instance));
                return false;
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Garand empty clip throw failed: {ex}");
                return true;
            }
        }
    }

    /// <summary>
    /// Reload on an empty M1 Garand: most of the time the hand pushes the operating rod forward; now and then the bolt
    /// slams home by itself as soon as the thumb leaves the clip. The animator plays one or the other from IdleVar
    /// (0 = push, 1 = on its own), which nothing else in the rifle's animator uses.
    /// </summary>
    public class GarandBoltSlamPatch : ModulePatch
    {
        private static readonly MethodInfo SetIdleVar = AccessTools.Method(typeof(AnimationControllerParametersTable), "SetIdleVar");
        private static PropertyInfo _animator;

        protected override MethodBase GetTargetMethod()
        {
            return typeof(Player.FirearmController.ReloadExternalMagOperation)
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Single(m => m.Name == "Start" && m.GetParameters().Length == 2
                             && m.GetParameters()[0].ParameterType == typeof(Player.FirearmController.ReloadExternalMagResult));
        }

        [PatchPostfix]
        private static void Postfix(Player.FirearmController.ReloadExternalMagOperation __instance)
        {
            try
            {
                if (!Garand.Is(__instance.Weapon) || __instance.FirearmsAnimator == null)
                {
                    return;
                }

                float slam = UnityEngine.Random.value < Plugin.Garand_BoltSlamChance.Value ? 1f : 0f;
                if (_animator == null)
                {
                    _animator = AccessTools.Property(__instance.FirearmsAnimator.GetType(), "Animator");
                }

                SetIdleVar.Invoke(null, new[] { _animator.GetValue(__instance.FirearmsAnimator), (object)slam });
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Garand bolt variant failed: {ex}");
            }
        }
    }
}
