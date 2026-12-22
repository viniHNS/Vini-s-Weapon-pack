using EFT.InventoryLogic;

namespace viniHNS.viniWW2Collection
{
    internal static class Krag
    {
        public const string WeaponTpl = "ca85352495d75cbdeeec7bf2";

        public static bool Is(Weapon weapon)
        {
            return weapon != null && (string)weapon.TemplateId == WeaponTpl;
        }

        /// <summary>The slot of the internal magazine, which is part of the rifle.</summary>
        public static bool IsMagazineSlot(Slot slot)
        {
            return slot != null && slot.ID == "mod_magazine" && Is(slot.ParentItem as Weapon);
        }
    }
}
