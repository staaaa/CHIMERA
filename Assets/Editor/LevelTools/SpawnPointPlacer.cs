using System.Collections.Generic;
using System.Linq;
using Level_Generation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace LevelTools
{
    /// <summary>
    /// Scatters spawn points over a room. Points on the ground have a walkable way to the doors, all have free space around.
    /// </summary>
    public static class SpawnPointPlacer
    {
        private const string ContainerName = "Spawn Points";
        private const float EnemyRadius = 0.6f;
        private const float MinFlyingHeight = 2.5f;
        private const int TriesPerDistance = 4000;

        public static void Place(Room room, Vector3 innerSize, int ground, int flying)
        {
            Transform old = room.transform.Find(ContainerName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform container = LevelPieces.Group(ContainerName, room.transform).transform;

            // The same room gets the same points every time
            Random.State state = Random.state;
            Random.InitState(Animator.StringToHash(room.name));

            Vector3[] doors = room.Walls.Select(w => GetDoorFloor(w.GetConnector())).ToArray();
            float doorDistance = room.Category == RoomCategory.Small ? 4f : 7f;
            var placed = new List<Vector3>();
            PlaceGroup(container, false, ground, innerSize, doors, doorDistance, placed);
            PlaceGroup(container, true, flying, innerSize, doors, doorDistance, placed);

            Random.state = state;
        }

        /// <summary>Floor just inside of a door.</summary>
        public static Vector3 GetDoorFloor(Connector connector)
        {
            Transform t = connector.transform;
            return t.position - t.forward * 1.5f + Vector3.down * (LevelPieces.DoorHeight / 2f);
        }

        public static bool IsReachable(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out NavMeshHit start, 0.6f, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(to, out NavMeshHit end, 0.6f, NavMesh.AllAreas)) return false;

            var path = new NavMeshPath();
            return NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) &&
                   path.status == NavMeshPathStatus.PathComplete;
        }

        private static void PlaceGroup(Transform container, bool isFlying, int count, Vector3 size, Vector3[] doors,
            float doorDistance, List<Vector3> placed)
        {
            int left = count;
            // Starts with a wide spacing and tightens it until all points fit
            for (float spacing = 10f; left > 0 && spacing > 1.4f; spacing *= 0.85f)
            {
                for (int i = 0; i < TriesPerDistance && left > 0; i++)
                {
                    Vector3 start = new Vector3(
                        Random.Range(-0.5f, 0.5f) * (size.x - 2f), Random.Range(0.6f, size.y - 1f), Random.Range(-0.5f, 0.5f) * (size.z - 2f));
                    if (!TryGetPoint(start, isFlying, doors, out Vector3 point)) continue;
                    if (doors.Any(d => Vector3.Distance(d, point) < doorDistance)) continue;
                    if (placed.Any(p => Vector3.Distance(p, point) < spacing)) continue;

                    Create(container, point, isFlying, count - left + 1);
                    placed.Add(point);
                    left--;
                }
            }
            if (left > 0) Debug.LogWarning($"[TOOL] {container.parent.name}: no place for {left} spawn points");
        }

        private static bool TryGetPoint(Vector3 start, bool isFlying, Vector3[] doors, out Vector3 point)
        {
            point = start;
            if (!Physics.Raycast(start, Vector3.down, out RaycastHit hit, 100f, 1, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < 0.99f || !hit.collider.CompareTag(LevelPieces.FloorTag)) return false;
            if (!NavMesh.SamplePosition(hit.point, out _, 0.3f, NavMesh.AllAreas)) return false;

            if (isFlying)
            {
                if (hit.distance < MinFlyingHeight || Physics.CheckSphere(start, EnemyRadius + 0.2f, 1, QueryTriggerInteraction.Ignore)) return false;
            }
            else
            {
                point = hit.point;
                if (Physics.CheckCapsule(point + Vector3.up * (EnemyRadius + 0.1f), point + Vector3.up * 1.6f, EnemyRadius, 1,
                        QueryTriggerInteraction.Ignore)) return false;
            }
            return IsReachable(doors[0], hit.point);
        }

        private static void Create(Transform container, Vector3 position, bool isFlying, int number)
        {
            GameObject point = LevelPieces.Group($"{(isFlying ? "Flying" : "Ground")} {number}", container);
            point.transform.position = position;
            var serialized = new SerializedObject(point.AddComponent<SpawnPoint>());
            serialized.FindProperty("isFlying").boolValue = isFlying;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
