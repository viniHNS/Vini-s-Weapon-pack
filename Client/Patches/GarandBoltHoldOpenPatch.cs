using System;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace viniHNS.viniWW2Collection.Patches
{
    /// <summary>
    /// M1 Garand: with no clip in the rifle and nothing in the chamber the bolt stays locked open,
    /// so the next clip always goes in through the open action and the reload ends with the op-rod push.
    /// The game closes the bolt every time a weapon is drawn, which is put right here.
    /// </summary>
    internal static class GarandBolt
    {
        public static void HoldOpenIfEmpty(Player.FirearmController.FirearmOperation operation)
        {
            try
            {
                Weapon weapon = operation.Weapon;
                Player player = operation.Player;
                if (weapon == null || player == null || !player.IsYourPlayer || !Garand.Is(weapon))
                {
                    return;
                }

                if (weapon.MalfState.State != Weapon.EMalfunctionState.None)
                {
                    return;
                }

                if (weapon.ChamberAmmoCount != 0 || weapon.GetCurrentMagazine() != null)
                {
                    return;
                }

                operation.FirearmsAnimator.SetBoltCatch(true);
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Garand bolt hold open failed: {ex}");
            }
        }
    }

    public class GarandBoltOpenOnDrawPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.SpawnOperation), "Start", new[] { typeof(Action) });
        }

        [PatchPostfix]
        private static void Postfix(Player.FirearmController.SpawnOperation __instance)
        {
            GarandBolt.HoldOpenIfEmpty(__instance);
        }
    }

    public class GarandBoltOpenOnIdlePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.Idling), "Start", new[] { typeof(Action) });
        }

        [PatchPostfix]
        private static void Postfix(Player.FirearmController.Idling __instance)
        {
            GarandBolt.HoldOpenIfEmpty(__instance);
        }
    }
}
