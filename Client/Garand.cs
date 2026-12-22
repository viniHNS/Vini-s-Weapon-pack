using EFT.InventoryLogic;

namespace viniHNS.viniWW2Collection
{
    internal static class Garand
    {
        public const string WeaponTpl = "faec7bebaa64bf8f5ff33dfb";

        public static bool Is(Weapon weapon)
        {
            return weapon != null && (string)weapon.TemplateId == WeaponTpl;
        }
    }
}
