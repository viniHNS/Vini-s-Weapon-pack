using System;
using System.Collections.Generic;
using System.Reflection;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace viniHNS.viniWW2Collection.Patches
{
    /// <summary>
    /// M1941 Johnson: the rotary magazine is loaded one round at a time through the gate on the right side.
    /// With a round in the chamber the bolt stays closed and the reload only fills the magazine;
    /// with an empty chamber the bolt is held open and chambers a round when it closes at the end.
    /// The game picks one of the two reloads by a fixed property of the weapon; here it is picked by the chamber.
    /// </summary>
    internal static class JohnsonReload
    {
        public static void Replace(Player.FirearmController controller, Dictionary<Type, Player.ItemHandsController.OperationFactoryDelegate> factories)
        {
            if (controller == null || factories == null || !Johnson.Is(controller.Item))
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
            if (controller != null && Johnson.Is(controller.Item))
            {
                controller._internalOperations.Remove(typeof(Player.FirearmController.ReloadInternalMagBase));
            }
        }
    }

    public class JohnsonReloadPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(typeof(Player.FirearmController), "GetOperationFactoryDelegates");
        }

        [PatchPostfix]
        private static void Postfix(Player.FirearmController __instance, Dictionary<Type, Player.ItemHandsController.OperationFactoryDelegate> __result)
        {
            JohnsonReload.Replace(__instance, __result);
        }
    }

    public class JohnsonClientReloadPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(typeof(ClientFirearmController), "GetOperationFactoryDelegates");
        }

        [PatchPostfix]
        private static void Postfix(ClientFirearmController __instance, Dictionary<Type, Player.ItemHandsController.OperationFactoryDelegate> __result)
        {
            JohnsonReload.Replace(__instance, __result);
        }
    }

    public class JohnsonIdlePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.Idling), "Start", new[] { typeof(Action) });
        }

        [PatchPostfix]
        private static void Postfix(Player.FirearmController.Idling __instance)
        {
            JohnsonReload.Forget(__instance.Controller);
        }
    }
}
