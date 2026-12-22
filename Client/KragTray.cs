using EFT;
using EFT.AssetsManager;
using EFT.InventoryLogic;
using UnityEngine;

namespace viniHNS.viniWW2Collection
{
    /// <summary>
    /// Springfield M1892 Krag: the rounds lying in the side magazine, seen through the open gate.
    /// The game only moves the rounds into the magazine when the whole reload ends, so the ones already dropped in are counted here.
    /// A new round is let go by the hand over the gate and falls in by itself.
    /// </summary>
    internal class KragTray : MonoBehaviour
    {
        private const string RoundName = "krag_round_";
        private const int Places = 5;

        // Local to the weapon: where the fingers let go of the round, and how fast the hand was moving (right, up).
        private static readonly Vector3 HandPosition = new Vector3(0.03f, -0.4535f, 0.009f);
        private static readonly Quaternion HandRotation = Quaternion.AngleAxis(-9f, Vector3.forward) * Quaternion.AngleAxis(4f, Vector3.right);
        private static readonly Vector2 HandSpeed = new Vector2(-0.118f, -0.085f);

        private readonly Transform[] _rounds = new Transform[Places];
        private readonly Vector3[] _home = new Vector3[Places];

        private Player.FirearmController _controller;
        private bool _ready;
        private bool _wasReloading;
        private int _shown;
        private Transform _falling;
        private KragRound _fall;

        public static void Attach(Player.FirearmController controller)
        {
            GameObject weaponObject = controller.ControllerGameObject;
            if (weaponObject == null)
            {
                return;
            }

            KragTray tray = weaponObject.GetComponent<KragTray>();
            if (tray == null)
            {
                tray = weaponObject.AddComponent<KragTray>();

                // The model goes back to the pool when the weapon is put away, the component must not stay on it.
                AssetPoolObject pooled = weaponObject.GetComponent<AssetPoolObject>();
                if (pooled != null)
                {
                    pooled.RegisteredComponentsToClean.Add(tray);
                }
            }

            tray.Init(controller);
        }

        private void Init(Player.FirearmController controller)
        {
            _controller = controller;
            if (!_ready)
            {
                _ready = FindRounds(controller.HandsHierarchy.transform);
            }

            enabled = _ready;
            if (_ready)
            {
                Settle(Count(out _wasReloading));
            }
        }

        private bool FindRounds(Transform root)
        {
            Transform first = TransformTools.FindTransformRecursive(root, RoundName + 1, false);
            for (int i = 0; i < Places; i++)
            {
                Transform round = first != null ? first.parent.Find(RoundName + (i + 1)) : null;
                if (round == null)
                {
                    Plugin.LogSource.LogWarning($"Krag: {RoundName}{i + 1} not found in the weapon model");
                    return false;
                }

                _rounds[i] = round;
                _home[i] = round.localPosition;
            }

            _fall = new KragRound(_home);
            return true;
        }

        private void OnDestroy()
        {
            if (_ready)
            {
                Settle(0);
            }
        }

        private void LateUpdate()
        {
            if (_controller == null)
            {
                return;
            }

            if (_falling != null)
            {
                Fall();
            }

            int count = Count(out bool reloading);
            if (count != _shown)
            {
                // The round that ends the reload is added after the reload is already over.
                if (count == _shown + 1 && (reloading || _wasReloading))
                {
                    Drop(_shown);
                }
                else
                {
                    Settle(count);
                }
            }

            _wasReloading = reloading;
        }

        private void Drop(int place)
        {
            Settle(place);
            _shown = place + 1;
            _falling = _rounds[place];
            _fall.Start(HandPosition, HandRotation, HandSpeed, place);
            _fall.Place(_falling);
            _falling.gameObject.SetActive(true);
        }

        private void Fall()
        {
            _fall.Advance(Time.deltaTime, _falling.parent.InverseTransformDirection(Physics.gravity));
            _fall.Place(_falling);
            if (_fall.IsSettled)
            {
                _falling = null;
            }
        }

        private void Settle(int count)
        {
            _shown = count;
            _falling = null;
            for (int i = 0; i < Places; i++)
            {
                if (_rounds[i] == null)
                {
                    continue;
                }

                _rounds[i].localPosition = _home[i];
                _rounds[i].localRotation = Quaternion.identity;
                _rounds[i].gameObject.SetActive(i < count);
            }
        }

        private int Count(out bool reloading)
        {
            Player.FirearmController.ReloadInternalMagBase reload = _controller.CurrentOperation as Player.FirearmController.ReloadInternalMagBase;
            reloading = reload != null && reload.State != Player.EOperationState.Finished;

            Magazine magazine = _controller.Item?.GetCurrentMagazine();
            if (magazine == null)
            {
                return 0;
            }

            int added = reloading ? reload.AmmoToLoadIntoMag : 0;
            return Mathf.Clamp(magazine.Count + added, 0, Places);
        }
    }
}
