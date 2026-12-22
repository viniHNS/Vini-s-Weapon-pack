using System.Linq;
using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using EFT.UI.WeaponModding;
using HarmonyLib;
using SPT.Reflection.Patching;
using UnityEngine;

namespace viniHNS.viniWW2Collection.Patches
{
    /// <summary>
    /// M1941 Johnson: the rotary magazine is part of the rifle, so its slot is not drawn.
    /// The slot has to stay on the weapon, the reload and the bolt read the rounds from it.
    /// </summary>
    public class JohnsonInspectSlotPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.GetDeclaredMethods(typeof(ModSlotView))
                .Single(m => m.Name == "Show" && m.GetParameters().Length == 4);
        }

        [PatchPostfix]
        private static void Postfix(Component __instance, Slot slot)
        {
            if (Johnson.IsMagazineSlot(slot))
            {
                __instance.gameObject.SetActive(false);
            }
        }
    }

    public class JohnsonModdingSlotPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(typeof(ModdingScreenSlotView), "Show");
        }

        [PatchPostfix]
        private static void Postfix(Component __instance, Slot slot)
        {
            if (Johnson.IsMagazineSlot(slot))
            {
                __instance.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>The filter buttons of the modding screen turn the slots on again.</summary>
    public class JohnsonModdingSlotFilterPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(typeof(ModdingScreenSlotView), "CheckVisibility");
        }

        [PatchPostfix]
        private static void Postfix(Component __instance, Slot ____slot)
        {
            if (Johnson.IsMagazineSlot(____slot))
            {
                __instance.gameObject.SetActive(false);
            }
        }
    }
}
