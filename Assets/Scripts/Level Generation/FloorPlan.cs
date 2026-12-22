using System.Collections.Generic;
using UnityEngine;

namespace Level_Generation
{
    public class PlannedRoom
    {
        public readonly Room Prefab;
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public readonly Bounds Bounds;
        public readonly int Depth;

        public readonly bool[] Open;
        public readonly bool[] Used;
        public readonly bool[] Blocked;

        public PlannedRoom(Room prefab, Vector3 position, Quaternion rotation, int depth)
        {
            Prefab = prefab;
            Position = position;
            Rotation = rotation;
            Depth = depth;
            Bounds = LevelGeometry.PlacedBounds(prefab.Bounds, position, rotation);

            int count = prefab.Walls.Count;
            Open = new bool[count];
            Used = new bool[count];
            Blocked = new bool[count];
        }

        public bool IsFree(int wall) => Open[wall] && !Used[wall] && !Blocked[wall];

        public Pose GetConnectorPose(int wall)
        {
            Pose local = PlacementMath.LocalPose(Prefab.transform, Prefab.Walls[wall].GetConnector().transform);
            return new Pose(Position + Rotation * local.position, Rotation * local.rotation);
        }
    }

    public class PlannedTransition
    {
        public Transition Prefab;
        public Vector3 Position;
        public Quaternion Rotation;
        public Bounds Bounds;
        public PlannedRoom From;
        public int FromWall;
        public PlannedRoom To;
        public int ToWall;
    }

    public class FloorPlan
    {
        public readonly List<PlannedRoom> Rooms = new List<PlannedRoom>();
        public readonly List<PlannedTransition> Transitions = new List<PlannedTransition>();
        public PlannedRoom StartRoom => Rooms[0];
        public PlannedRoom PerkRoom;
    }

    public static class PlacementMath
    {
        public static Pose LocalPose(Transform root, Transform child)
        {
            return new Pose(root.InverseTransformPoint(child.position), Quaternion.Inverse(root.rotation) * child.rotation);
        }

        /// <summary>Finds where to put an object, so that its connector meets the target connector face to face.</summary>
        public static Pose Snap(Pose localConnector, Pose targetConnector)
        {
            Vector3 currentForward = Vector3.ProjectOnPlane(localConnector.rotation * Vector3.forward, Vector3.up).normalized;
            Vector3 targetForward = Vector3.ProjectOnPlane(-(targetConnector.rotation * Vector3.forward), Vector3.up).normalized;

            float angle = Vector3.SignedAngle(currentForward, targetForward, Vector3.up);
            Quaternion rotation = Quaternion.AngleAxis(Mathf.Round(angle / 90f) * 90f, Vector3.up);
            return new Pose(targetConnector.position - rotation * localConnector.position, rotation);
        }
    }
}
