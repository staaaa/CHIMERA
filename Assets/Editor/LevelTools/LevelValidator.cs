using System.Collections.Generic;
using System.Linq;
using Level_Generation;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LevelTools
{
    /// <summary>Checks if room and corridor prefabs follow the rules that the level generator relies on.</summary>
    public static class LevelValidator
    {
        private const float Tolerance = 0.05f;

        [MenuItem("Tools/CHIMERA/Validate rooms and transitions")]
        public static void ValidateFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string scene = EditorSceneManager.GetActiveScene().path;
            ValidateAll();
            if (!string.IsNullOrEmpty(scene)) EditorSceneManager.OpenScene(scene);
        }

        /// <summary>For the command line: -executeMethod LevelTools.LevelValidator.Run</summary>
        public static void Run() => EditorApplication.Exit(ValidateAll() == 0 ? 0 : 1);

        public static List<T> Prefabs<T>() where T : MonoBehaviour
        {
            return AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/PREFABS" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)).GetComponent<T>())
                .Where(c => c != null)
                .OrderBy(c => c.name)
                .ToList();
        }

        /// <summary>Returns the number of problems. Uses an empty scene.</summary>
        public static int ValidateAll()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int problems = 0;
            int checkedCount = 0;

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/PREFABS" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                bool isRoom = prefab.GetComponent<Room>() != null;
                if (!isRoom && prefab.GetComponent<Transition>() == null) continue;

                GameObject instance = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
                Physics.SyncTransforms();
                List<string> found = isRoom
                    ? Check(instance.GetComponent<Room>()).ToList()
                    : Check(instance.GetComponent<Transition>()).ToList();
                if (!instance.TryGetComponent(out AreaLights lights) || lights.Lamps.Count(l => l != null) == 0)
                    found.Add("no lamps, use Tools/CHIMERA/Add lamps where they are missing");
                Object.DestroyImmediate(instance);

                foreach (string problem in found) Debug.LogError($"[TOOL] {prefab.name}: {problem}", prefab);
                problems += found.Count;
                checkedCount++;
            }

            Debug.Log($"[TOOL] Validated {checkedCount} prefabs, problems: {problems}");
            return problems;
        }

        private static IEnumerable<string> Check(Room room)
        {
            if (room.Bounds == null || !room.Bounds.isTrigger)
            {
                yield return "no trigger BoxCollider with the room bounds";
                yield break;
            }
            if (room.Walls.Count == 0) yield return "no doors";

            foreach (Wall wall in room.Walls)
            {
                wall.SetOpen(true);
                Physics.SyncTransforms();
                foreach (string problem in CheckConnector(wall.GetConnector(), room.Bounds, 0.5f)) yield return $"{wall.name}: {problem}";
            }

            if (room.Category == RoomCategory.PerkMachine)
            {
                if (room.GetComponentInChildren<FloorExit>() == null) yield return "no exit to the next floor";
                yield break;
            }

            var surface = room.GetComponent<NavMeshSurface>();
            if (surface == null || surface.navMeshData == null)
            {
                yield return "no baked NavMesh, use Tools/CHIMERA/Rebake selected room";
                yield break;
            }

            Vector3 firstDoor = SpawnPointPlacer.GetDoorFloor(room.Walls[0].GetConnector());
            foreach (Wall wall in room.Walls)
            {
                if (!SpawnPointPlacer.IsReachable(firstDoor, SpawnPointPlacer.GetDoorFloor(wall.GetConnector())))
                    yield return $"{wall.name}: no way on foot to this door";
            }

            SpawnPoint[] points = room.GetComponentsInChildren<SpawnPoint>();
            if (points.Length < 5) yield return $"only {points.Length} spawn points";
            if (points.All(p => p.IsFlying)) yield return "no spawn points on the ground";
            foreach (SpawnPoint point in points)
            {
                if (!room.ContainsPoint(point.transform.position)) yield return $"{point.name} is outside of the room";
                else if (!point.IsFlying && !SpawnPointPlacer.IsReachable(point.transform.position, firstDoor))
                    yield return $"{point.name} has no way to the doors";
            }
        }

        private static IEnumerable<string> Check(Transition transition)
        {
            if (transition.Bounds == null || !transition.Bounds.isTrigger)
            {
                yield return "no trigger BoxCollider with the corridor bounds";
                yield break;
            }
            if (transition.EntryDoor == null || transition.ExitDoor == null)
            {
                yield return "no doors";
                yield break;
            }

            transition.EntryDoor.SetOpen(true);
            transition.ExitDoor.SetOpen(true);
            Physics.SyncTransforms();
            foreach (Connector connector in new[] { transition.EntryConnector, transition.ExitConnector })
            {
                foreach (string problem in CheckConnector(connector, transition.Bounds, 0f)) yield return $"{connector.name}: {problem}";
            }
            foreach (Door door in new[] { transition.EntryDoor, transition.ExitDoor })
            {
                Connector connector = door == transition.EntryDoor ? transition.EntryConnector : transition.ExitConnector;
                if (Vector3.Distance(door.transform.position, connector.transform.position) > Tolerance ||
                    Vector3.Angle(door.transform.forward, connector.transform.forward) > 1f)
                    yield return $"{door.name} is not in its connector";
            }
        }

        /// <param name="depth">Expected distance from the connector to the outer side of the bounds.</param>
        private static IEnumerable<string> CheckConnector(Connector connector, BoxCollider bounds, float depth)
        {
            Transform t = connector.transform;
            Vector3 forward = t.forward;

            float yaw = Mathf.Repeat(t.eulerAngles.y, 90f);
            if (Mathf.Min(yaw, 90f - yaw) > 0.5f || Mathf.Abs(forward.y) > 0.01f)
                yield return "connector is not turned by a multiple of 90 degrees";

            Bounds world = bounds.bounds;
            float edge = Vector3.Dot(world.center, forward) + Mathf.Abs(Vector3.Dot(world.extents, Abs(forward)));
            float actual = edge - Vector3.Dot(t.position, forward);
            if (Mathf.Abs(actual - depth) > Tolerance)
                yield return $"connector is {actual:F2} m from the edge of the bounds, should be {depth:F2} m";

            var halfOpening = new Vector3(LevelPieces.DoorWidth / 2f - 0.05f, LevelPieces.DoorHeight / 2f - 0.05f, 0.4f);
            if (Physics.CheckBox(t.position, halfOpening, t.rotation, 1, QueryTriggerInteraction.Ignore))
                yield return "opening is blocked or smaller than 2x3 m";

            Vector3 inside = t.position - forward * (depth + 0.7f);
            float toFloor = LevelPieces.DoorHeight / 2f;
            if (!Physics.Raycast(inside, Vector3.down, out RaycastHit hit, toFloor + 0.1f, 1, QueryTriggerInteraction.Ignore))
                yield return "no floor at the height of the door";
            else if (!hit.collider.CompareTag(LevelPieces.FloorTag))
                yield return $"{hit.collider.name} in front of the door has no Floor tag";
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }
}
