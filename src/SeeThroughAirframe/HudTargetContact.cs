using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class HudTargetContact
    {
        public int Id;
        public Unit Unit;
        public Aircraft Aircraft;
        public Vector3 Position;
        public string Name = string.Empty;
        public string Type = string.Empty;
        public float Range;
        public bool IsLocked;
        public bool IsPlayer;
        public bool IsFriendly;
        public bool IsAircraft;
        public bool IsGround;
        public bool IsStale;
        public float StaleAlpha = 1f;
    }
}
