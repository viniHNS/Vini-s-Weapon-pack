using UnityEngine;

namespace viniHNS.viniWW2Collection
{
    /// <summary>
    /// Springfield M1892 Krag: a loose cartridge dropped in the open gate. It falls on the tray, tips, bounces and rolls in under the bolt.
    /// Solved across the rifle (x to the right, y up) with two points of mass along the cartridge, in metres and local to the weapon.
    /// </summary>
    internal class KragRound
    {
        private const float Step = 1f / 480f;
        private const float MaxFrame = 0.1f; // a long freeze does not become a long calculation
        private const float MassOffset = 0.023f; // from the middle of the cartridge to each point of mass
        private const float HalfLength = 0.0424f;
        private const float Radius = 0.006f;

        private const float FloorHeight = -0.00455f; // at FloorOrigin, along the barrel
        private const float FloorSlope = -0.0567f;
        private const float FloorOrigin = -0.45f;
        private const float FloorEdge = 0.0273f;
        private const float LeftWall = -0.0185f;
        private const float RearWall = -0.4117f;
        private static readonly Vector2 Roof = new Vector2(0.0167f, 0.0098f); // corner over the gate

        private const float Bounce = 0.32f;
        private const float Friction = 0.4f;
        private const float QuietSpeed = 0.12f; // slower hits do not bounce
        private const float MinInward = 3f; // whatever way the rifle points, it still goes in
        private const float MinDown = 4f;

        private const float SettleStart = 0.4f; // seconds
        private const float SettleTime = 0.2f;

        // Where the cartridge touches things: distance from its middle (nose to rim) and radius there.
        private static readonly Vector2[] Contacts =
        {
            new Vector2(-0.038f, 0.0024f),
            new Vector2(-0.008f, 0.0055f),
            new Vector2(0.04f, 0.006f)
        };

        private readonly Vector3[] _places;

        private int _place;
        private Vector2 _nose;
        private Vector2 _base;
        private Vector2 _noseSpeed;
        private Vector2 _baseSpeed;
        private float _depth; // along the barrel
        private float _roll;
        private float _time;
        private float _pending;

        /// <param name="places">Where each round ends up, local to the weapon.</param>
        public KragRound(Vector3[] places)
        {
            _places = places;
        }

        /// <summary>Lets go of a round. The same object is used for all of them, one at a time.</summary>
        public void Start(Vector3 position, Quaternion rotation, Vector2 speed, int place)
        {
            Vector3 axis = rotation * Vector3.up;
            Vector2 middle = new Vector2(position.x, position.z);
            Vector2 half = new Vector2(axis.x, axis.z) * MassOffset;

            _place = place;
            _nose = middle - half;
            _base = middle + half;
            _noseSpeed = speed;
            _baseSpeed = speed;
            _depth = position.y;
            _roll = 0f;
            _time = 0f;
            _pending = 0f;
        }

        public bool IsSettled => _time >= SettleStart + SettleTime;

        public void Place(Transform round)
        {
            Vector2 middle = (_nose + _base) * 0.5f;
            Vector3 position = new Vector3(middle.x, _depth, middle.y);
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, Axis());
            float settled = Mathf.SmoothStep(0f, 1f, (_time - SettleStart) / SettleTime);

            round.localPosition = Vector3.Lerp(position, _places[_place], settled);
            round.localRotation = Quaternion.Slerp(rotation, Quaternion.identity, settled) * Quaternion.AngleAxis(_roll * Mathf.Rad2Deg, Vector3.up);
        }

        /// <param name="gravity">Local to the weapon.</param>
        public void Advance(float time, Vector3 gravity)
        {
            Vector2 pull = new Vector2(Mathf.Min(gravity.x, -MinInward), Mathf.Min(gravity.z, -MinDown));
            _pending += Mathf.Min(time, MaxFrame);
            while (_pending >= Step)
            {
                _pending -= Step;
                _time += Step;
                Move(pull);
            }
        }

        private Vector3 Axis()
        {
            Vector2 across = (_base - _nose) / (2f * MassOffset);
            return new Vector3(across.x, Mathf.Sqrt(Mathf.Max(0.25f, 1f - across.sqrMagnitude)), across.y);
        }

        private void Move(Vector2 pull)
        {
            float before = _nose.x + _base.x;
            _noseSpeed += pull * Step;
            _baseSpeed += pull * Step;
            _nose += _noseSpeed * Step;
            _base += _baseSpeed * Step;

            bool onTray = false;
            foreach (Vector2 contact in Contacts)
            {
                float along = 0.5f + contact.x / (2f * MassOffset);
                onTray |= TouchTray(along, contact);
                TouchWalls(along, contact.y);
                TouchRounds(along, contact.y);
            }

            if (onTray)
            {
                _roll += (_nose.x + _base.x - before) * 0.5f / Radius;
            }

            _depth += (_places[_place].y - _depth) * 10f * Step;
            _depth = Mathf.Min(_depth, RearWall - HalfLength * Axis().y);
        }

        private bool TouchTray(float along, Vector2 contact)
        {
            Vector2 point = Vector2.LerpUnclamped(_nose, _base, along);
            float floor = FloorHeight + FloorSlope * (_depth + contact.x * Axis().y - FloorOrigin);
            if (point.x < FloorEdge)
            {
                if (point.y >= floor + contact.y)
                {
                    return false;
                }

                Touch(along, Vector2.up, floor + contact.y - point.y);
                return true;
            }

            return TouchCorner(along, point - new Vector2(FloorEdge, floor), contact.y);
        }

        private void TouchWalls(float along, float radius)
        {
            Vector2 point = Vector2.LerpUnclamped(_nose, _base, along);
            TouchCorner(along, point - new Vector2(Mathf.Min(point.x, Roof.x), Mathf.Max(point.y, Roof.y)), radius);

            point = Vector2.LerpUnclamped(_nose, _base, along);
            if (point.x < LeftWall + radius)
            {
                Touch(along, Vector2.right, LeftWall + radius - point.x);
            }
        }

        private void TouchRounds(float along, float radius)
        {
            for (int i = 0; i < _place; i++)
            {
                Vector2 offset = Vector2.LerpUnclamped(_nose, _base, along) - new Vector2(_places[i].x, _places[i].z);
                if (offset.sqrMagnitude >= 4f * radius * radius)
                {
                    continue;
                }

                float distance = offset.magnitude;
                Touch(along, offset / Mathf.Max(distance, 1E-06f), Mathf.Min(2f * radius - distance, 0.0004f));
            }
        }

        private bool TouchCorner(float along, Vector2 offset, float radius)
        {
            if (offset.sqrMagnitude >= radius * radius)
            {
                return false;
            }

            float distance = offset.magnitude;
            if (distance < 1E-06f)
            {
                return false;
            }

            Touch(along, offset / distance, radius - distance);
            return true;
        }

        /// <summary>Pushes the cartridge out of whatever it hit, with bounce and friction.</summary>
        private void Touch(float along, Vector2 normal, float overlap)
        {
            float mass = (1f - along) * (1f - along) + along * along;
            float noseShare = (1f - along) / mass;
            float baseShare = along / mass;
            _nose += normal * (noseShare * overlap);
            _base += normal * (baseShare * overlap);

            Vector2 speed = Vector2.LerpUnclamped(_noseSpeed, _baseSpeed, along);
            float hit = -Vector2.Dot(speed, normal);
            if (hit <= 0f)
            {
                return;
            }

            float push = hit > QuietSpeed ? hit * (1f + Bounce) : hit;
            Vector2 slip = speed + normal * hit;
            Vector2 change = normal * push - Vector2.ClampMagnitude(slip, Friction * push);
            _noseSpeed += change * noseShare;
            _baseSpeed += change * baseShare;
        }
    }
}
