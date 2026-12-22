using System;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SPT.Reflection.Patching;
using UnityEngine;

namespace viniHNS.viniWW2Collection.Patches
{
    /// <summary>
    /// M1 Garand: the empty en-bloc clip leaves the rifle and drops to the ground as a real item,
    /// the same way a magazine is dropped by a quick reload.
    /// </summary>
    internal static class GarandClip
    {
        private const string PingSound = "GarandPing";

        /// <summary>True when the rifle holds an empty clip and nothing in the chamber.</summary>
        public static bool ShouldEject(Player.FirearmController.FirearmOperation operation, out Magazine clip)
        {
            clip = null;
            if (!Plugin.Garand_EjectClip.Value)
            {
                return false;
            }

            Weapon weapon = operation.Weapon;
            Player player = operation.Player;
            if (weapon == null || player == null || !player.IsYourPlayer || !Garand.Is(weapon))
            {
                return false;
            }

            if (weapon.MalfState.State != Weapon.EMalfunctionState.None || weapon.ChamberAmmoCount != 0)
            {
                return false;
            }

            clip = weapon.GetCurrentMagazine();
            return clip != null && clip.Count == 0;
        }

        public static void Eject(Player.FirearmController.FirearmOperation operation, Magazine clip, bool playPing)
        {
            if (Singleton<GameWorld>.Instance == null)
            {
                return;
            }

            Weapon weapon = operation.Weapon;
            Player player = operation.Player;
            Slot slot = weapon.GetMagazineSlot();
            InventoryController inventory = player.InventoryController;

            // where the clip is right now, read before its model is taken off the rifle
            Launch launch = Aim(operation);

            var removed = ItemManipulator.Remove(clip, inventory, false);
            if (removed.Failed)
            {
                Plugin.LogSource.LogWarning($"Garand clip could not be removed from the rifle: {removed.Error}");
                return;
            }

            removed.Value.RaiseEvents(inventory, CommandStatus.Begin);
            removed.Value.RaiseEvents(inventory, CommandStatus.Succeed);

            operation.Firearms.RemoveMod(slot);
            operation.FirearmsAnimator.SetMagInWeapon(false);
            operation.FirearmsAnimator.SetAmmoOnMag(0);

            // only the weight changes here; the full refresh restarts the recoil of a shot still playing
            // and is done by the game at the end of the next reload
            operation.Controller.RecalculateErgonomic();

            // after the last shot the ping comes from the shot animation; anywhere else it is played here
            if (playPing && operation.Controller.WeaponSoundPlayer != null)
            {
                operation.Controller.WeaponSoundPlayer.SoundEventHandler(PingSound);
            }

            Throw(player, clip, launch);
        }

        public struct Launch
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Velocity;
            public Vector3 Spin;
        }

        /// <summary>
        /// Where the clip model is now and how it leaves the rifle: out of the top of the receiver, converted from the
        /// first person rig to the world like the game does for a dropped magazine.
        /// </summary>
        public static Launch Aim(Player.FirearmController.FirearmOperation operation)
        {
            Player player = operation.Player;
            BifacialTransform body = player.PlayerBones.BodyTransform;
            Transform original = body.Original;
            Transform clipTransform = operation.Firearms.GetModTransform(EWeaponModType.mod_magazine);
            Transform frame = clipTransform.parent != null && clipTransform.parent.parent != null ? clipTransform.parent.parent : clipTransform;
            Quaternion toWorld = body.rotation * Quaternion.Inverse(original.rotation);

            // receiver axes: +Z up, +X right, +Y towards the shooter
            Vector3 up = toWorld * frame.TransformDirection(Vector3.forward);
            Vector3 right = toWorld * frame.TransformDirection(Vector3.right);
            Vector3 back = toWorld * frame.TransformDirection(Vector3.up);

            float speed = Plugin.Garand_EjectSpeed.Value;
            return new Launch
            {
                Position = body.TransformPoint(original.InverseTransformPoint(clipTransform.position)),
                Rotation = toWorld * clipTransform.rotation,
                Velocity = (up * 0.8f + Vector3.up * 0.2f).normalized * speed
                           + right * UnityEngine.Random.Range(0.3f, 0.7f)
                           + back * UnityEngine.Random.Range(0.1f, 0.4f)
                           + player.Velocity,
                Spin = new Vector3(
                    UnityEngine.Random.Range(-9f, 9f),
                    UnityEngine.Random.Range(-9f, 9f),
                    UnityEngine.Random.Range(-9f, 9f))
            };
        }

        public static void Throw(Player player, Item clip, Launch launch)
        {
            GameWorld gameWorld = Singleton<GameWorld>.Instance;
            if (gameWorld == null)
            {
                return;
            }

            gameWorld.ThrowItem(clip, player, launch.Position, launch.Rotation, launch.Velocity, launch.Spin, true, true, 0f);
        }
    }

    /// <summary>
    /// Last round fired: runs when the single-shot operation is about to end, after the bolt catch and the ping of that shot.
    /// </summary>
    public class GarandClipEjectPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.FireOperation), "ExitOperation");
        }

        [PatchPrefix]
        private static void Prefix(Player.FirearmController.FireOperation __instance)
        {
            try
            {
                if (GarandClip.ShouldEject(__instance, out Magazine clip))
                {
                    GarandClip.Eject(__instance, clip, false);
                }
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Garand clip eject failed: {ex}");
            }
        }
    }

    /// <summary>
    /// Malfunction cleared on the last round: the clip is empty and the chamber was cleared, so the clip
    /// leaves the rifle with the ping and the bolt stays open (set by the idle patch right after).
    /// </summary>
    public class GarandClipEjectOnRepairPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.FirearmController.RepairMalfunction), "OnMalfunctionOffEvent");
        }

        [PatchPrefix]
        private static void Prefix(Player.FirearmController.RepairMalfunction __instance)
        {
            try
            {
                if (GarandClip.ShouldEject(__instance, out Magazine clip))
                {
                    GarandClip.Eject(__instance, clip, true);
                }
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError($"Garand clip eject after repair failed: {ex}");
            }
        }
    }
}
