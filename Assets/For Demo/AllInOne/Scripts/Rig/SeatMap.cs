using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Where the three people stand: on a circle of 2 m around the room centre, 120 degrees apart, facing the centre.
    /// Boards and panels are placed in the seat frame of a role (the centre, turned by the seat's yaw), which makes them
    /// the same for all three.
    /// </summary>
    public static class SeatMap
    {
        public const float SeatDistance = 2f;

        /// <summary>The walkable floor of the room is a little below zero.</summary>
        public const float FloorHeight = -0.0951f;

        public const float EyeHeight = 1.6f;

        public static float Yaw(TriadRole role) => role == TriadRole.Follower ? 120f : role == TriadRole.Observer ? -120f : 0f;

        public static Quaternion Rotation(TriadRole role) => Quaternion.Euler(0f, Yaw(role), 0f);

        /// <summary>Where a person with this role stands.</summary>
        public static Pose Seat(TriadRole role) => new Pose(Rotation(role) * new Vector3(0f, 0f, -SeatDistance), Rotation(role));

        /// <summary>Where the start panel is used. The same place as the Leader's seat.</summary>
        public static Pose Lobby => Seat(TriadRole.Leader);

        /// <summary>Where somebody looks at a room before taking a seat: opposite the Leader, between the two other seats.</summary>
        public static Pose Visitor => new Pose(new Vector3(0f, 0f, 2.6f), Quaternion.Euler(0f, 180f, 0f));

        /// <summary>The centre of the room in the direction of a seat.</summary>
        public static Pose Frame(TriadRole role) => new Pose(Vector3.zero, Rotation(role));

        public static TriadRole LeftNeighbour(TriadRole role) =>
            role == TriadRole.Leader ? TriadRole.Follower : role == TriadRole.Follower ? TriadRole.Observer : TriadRole.Leader;

        public static TriadRole RightNeighbour(TriadRole role) =>
            role == TriadRole.Leader ? TriadRole.Observer : role == TriadRole.Follower ? TriadRole.Leader : TriadRole.Follower;

        /// <summary>Keeps a point inside the hexagonal room, with some distance to the walls.</summary>
        public static Vector3 ClampToRoom(Vector3 point, float apothem = 3.4f)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector3 normal = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
                float over = Vector3.Dot(point, normal) - apothem;
                if (over > 0f) point -= normal * over;
            }
            return point;
        }
    }
}
