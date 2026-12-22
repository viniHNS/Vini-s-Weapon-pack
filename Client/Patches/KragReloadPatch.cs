using System;
using System.Collections.Generic;
using System.Reflection;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace viniHNS.viniWW2Collection.Patches
{
    /// <summary>
    /// Springfield M1892 Krag: the side magazine is loaded with the bolt closed.
    /// With a round in the chamber the reload only fills the magazine and that round stays where it is;
    /// with an empty chamber the bolt is worked at the end, like any other bolt action.
    /// The game picks one of the two reloads by a fixed property of the weapon; here it is picked by the chamber.
    /// </summary>
    internal static class KragReload
    {
        public static void Replace(Player.FirearmController controller, Dictionary<Type, Player.ItemHandsController.OperationFactoryDelegate> factories)
        {
            if (controller == null || factories == null || !Krag.Is(controller.Item))
            {
                return;
            }

            factories[typeof(Player.FirearmController.ReloadInternalMagBase)] = () => Create(controller);
        }

        private static Player.ObjectInHandsOperation Create(Player.FirearmController controller)
        {
            bool chamberLoaded = controller.Item.ChamberAmmoCount > 0;

            if (controller is ClientFirearmController)
            {
                if (chamberLoaded)
                {
                    return new ClientFirearmController.ClientPlayerReloadInternalMagOperation(controller);
                }

                return new ClientFirearmController.ClientPlayerReloadInternalMagWithOpenBoltOperation(controller);
            }

            if (chamberLoaded)
            {
                return new Player.FirearmController.ReloadInternalMagOperation(controller);
            }

            return new Player.FirearmController.ReloadInternalMagWithOpenBoltOperation(controller);
        }

        /// <summary>The game keeps the first reload operation it creates; dropping it makes every reload choose again.</summary>
        public static void Forget(Player.FirearmController controller)
        {
            if (controller != null && Krag.Is(controller.Item))
            {
                controller._internalOperations.Remove(typeof(Player.FirearmController.ReloadInternalMagBase));
            }
        }
    }

    public class KragReloadPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(typeof(Player.FirearmController), "GetOperationFactoryDelegates");
        }

        [PatchPostfix]
        private static void Postfix(Player.FirearmController __instance, Dictionary<Type, Player.ItemHandsController.OperationFactoryDelegate> __result)
        {
            KragReload.Replace(__instance, __result);
        }
    }

    public class KragClientReloadPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(typeof(ClientFirearmController), "GetOperationFactoryDelegates");
        }

        [PatchPostfix]
        private static void Postfix(ClientFirearmController __instance, Dictionary<Type, Player.ItemHandsController.OperationFactoryDelegate> __result)
        {
            KragReload.Replace(__instance, __result);
        }
    }

    public class KragIdlePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.Idling), "Start", new[] { typeof(Action) });
        }

        [PatchPostfix]
        private static void Postfix(Player.FirearmController.Idling __instance)
        {
            KragReload.Forget(__instance.Controller);
        }
    }

    public class KragTrayPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.SpawnOperation), "Start", new[] { typeof(Action) });
        }

        [PatchPostfix]
        private static void Postfix(Player.FirearmController.SpawnOperation __instance)
        {
            try
            {
                if (__instance.Player != null && __instance.Player.IsYourPlayer && Krag.Is(__instance.Weapon))
                {
                    KragTray.Attach(__instance.Controller);
                }
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Krag magazine rounds failed: {ex}");
            }
        }
    }
}
