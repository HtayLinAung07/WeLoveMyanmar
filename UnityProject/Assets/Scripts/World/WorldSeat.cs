using UnityEngine;

namespace Eldoria
{
    /// <summary>A world seat that the player can use with the sit shortcut.</summary>
    public sealed class WorldSeat : MonoBehaviour
    {
        public Transform sitPoint;
        public Transform standPoint;
        public string seatName = "seat";

        private PlayerController occupant;

        public Transform SitPoint { get { return sitPoint != null ? sitPoint : transform; } }
        public Transform StandPoint { get { return standPoint; } }
        public bool IsAvailable { get { return occupant == null; } }

        public bool TryClaim(PlayerController player)
        {
            if (player == null || (occupant != null && occupant != player)) return false;
            occupant = player;
            return true;
        }

        public void Release(PlayerController player)
        {
            if (occupant == player) occupant = null;
        }

        public static WorldSeat FindClosestAvailable(Vector3 position, float radius)
        {
            WorldSeat[] seats = Object.FindObjectsByType<WorldSeat>();
            WorldSeat best = null;
            float bestDistance = radius * radius;
            for (int i = 0; i < seats.Length; i++)
            {
                WorldSeat seat = seats[i];
                if (seat == null || !seat.IsAvailable) continue;
                float distance = (seat.SitPoint.position - position).sqrMagnitude;
                if (distance > bestDistance) continue;
                best = seat;
                bestDistance = distance;
            }
            return best;
        }
    }
}
