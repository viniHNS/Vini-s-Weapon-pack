using EFT.InventoryLogic;

namespace viniHNS.viniWW2Collection
{
    internal static class Johnson
    {
        public const string WeaponTpl = "ebb8c8db25b953b7f2ad6c0d";

        public static bool Is(Weapon weapon)
        {
            return weapon != null && (string)weapon.TemplateId == WeaponTpl;
        }

        /// <summary>The slot of the rotary magazine, which is part of the rifle.</summary>
        public static bool IsMagazineSlot(Slot slot)
        {
            return slot != null && slot.ID == "mod_magazine" && Is(slot.ParentItem as Weapon);
        }
    }
}
