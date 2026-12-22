using System.Collections.Generic;
using System.Linq;
using Level_Generation;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace LevelTools
{
    /// <summary>
    /// Hangs lamps under the ceilings of rooms and corridors. They are normal lights in the prefab and can be moved by hand.
    /// </summary>
    public static class LampPlacer
    {
        private const string GroupName = "Lamps";
        private const string MaterialPath = "Assets/Materials/Lamp.mat";
        private const float CorridorSpacing = 7f;
        private const float SpotAngle = 150f;
        private const float InnerSpotAngle = 70f;
        private const float Brightness = 1.1f;
        private static readonly Color LampColor = new Color(1f, 0.93f, 0.82f);

        [MenuItem("Tools/CHIMERA/Rebuild lamps in selected rooms and transitions")]
        public static void RebuildSelected() => Run(Selection.gameObjects.Select(AssetDatabase.GetAssetPath), true);

        [MenuItem("Tools/CHIMERA/Add lamps where they are missing")]
        public static void AddMissing()
        {
            Run(AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/PREFABS" }).Select(AssetDatabase.GUIDToAssetPath), false);
        }

        private static void Run(IEnumerable<string> paths, bool replace)
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string scene = EditorSceneManager.GetActiveScene().path;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            foreach (string path in paths.ToList())
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || prefab.GetComponent<Room>() == null && prefab.GetComponent<Transition>() == null) continue;
                if (!replace && prefab.GetComponent<AreaLights>() != null) continue;
                Place(path, prefab);
            }

            if (!string.IsNullOrEmpty(scene)) EditorSceneManager.OpenScene(scene);
        }

        private static void Place(string path, GameObject prefab)
        {
            // Physics works only in an opened scene, the prefab itself is changed separately to keep it clean
            GameObject probe = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            Physics.SyncTransforms();
            List<(Vector3 position, float height)> places = probe.TryGetComponent(out Room room)
                ? FindInRoom(room)
                : FindInCorridor(probe.GetComponent<Transition>());
            Object.DestroyImmediate(probe);
            if (places.Count == 0)
            {
                Debug.LogError($"[TOOL] {prefab.name}: no place for a lamp", prefab);
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            Transform old = root.transform.Find(GroupName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform group = LevelPieces.Group(GroupName, root.transform).transform;
            List<Light> lamps = places.Select((p, i) => CreateLamp(group, p.position, p.height, Brightness / GetOverlap(places, i))).ToList();

            if (!root.TryGetComponent(out AreaLights lights)) lights = root.AddComponent<AreaLights>();
            var serialized = new SerializedObject(lights);
            SerializedProperty list = serialized.FindProperty("lamps");
            list.arraySize = lamps.Count;
            for (int i = 0; i < lamps.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = lamps[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[TOOL] {prefab.name}: {lamps.Count} lamps");
        }

        // An even grid, without places inside of pillars and filled corners
        private static List<(Vector3, float)> FindInRoom(Room room)
        {
            var places = new List<(Vector3, float)>();
            // Bounds include floor, roof and walls 1 m thick
            Bounds inner = room.Bounds.bounds;
            inner.Expand(-2f);
            float spacing = Mathf.Clamp(inner.size.y * 1.4f, 9f, 20f);
            int countX = Mathf.Max(1, Mathf.RoundToInt(inner.size.x / spacing));
            int countZ = Mathf.Max(1, Mathf.RoundToInt(inner.size.z / spacing));
            float cellX = inner.size.x / countX;
            float cellZ = inner.size.z / countZ;
            float reach = Mathf.Min(cellX, cellZ) * 0.3f;

            for (int x = 0; x < countX; x++)
            for (int z = 0; z < countZ; z++)
            {
                var middle = new Vector3(inner.min.x + (x + 0.5f) * cellX, inner.max.y, inner.min.z + (z + 0.5f) * cellZ);
                foreach (Vector3 offset in Offsets(reach, middle - inner.center))
                {
                    if (!TryGetHeight(middle + offset, out float height)) continue;
                    places.Add((middle + offset, height));
                    break;
                }
            }
            return places;
        }

        // The closest first, but rather towards the middle of the room than behind a pillar
        private static IEnumerable<Vector3> Offsets(float reach, Vector3 fromCenter)
        {
            int steps = Mathf.FloorToInt(reach);
            return Enumerable.Range(-steps, 2 * steps + 1)
                .SelectMany(x => Enumerable.Range(-steps, 2 * steps + 1).Select(z => new Vector3(x, 0f, z)))
                .OrderBy(o => o.magnitude + 0.5f * new Vector2(fromCenter.x + o.x, fromCenter.z + o.z).magnitude);
        }

        private static bool TryGetHeight(Vector3 ceiling, out float height)
        {
            height = 0f;
            if (IsInsideSolid(ceiling + Vector3.down * 0.7f)) return false;
            if (Physics.CheckSphere(ceiling + Vector3.down * 0.7f, 0.6f, 1, QueryTriggerInteraction.Ignore)) return false;
            if (!Physics.Raycast(ceiling + Vector3.down * 0.7f, Vector3.down, out RaycastHit hit, 100f, 1, QueryTriggerInteraction.Ignore)) return false;
            height = ceiling.y - hit.point.y;
            return height > 2.5f;
        }

        // Pillars are hollow for physics: a ray from the inside does not hit them, a ray from the outside does
        private static bool IsInsideSolid(Vector3 point)
        {
            const float far = 200f;
            HashSet<Collider> Hits(Vector3 origin, Vector3 direction) =>
                Physics.RaycastAll(origin, direction, far, 1, QueryTriggerInteraction.Ignore).Select(h => h.collider).ToHashSet();
            return Hits(point + Vector3.right * far, Vector3.left).Except(Hits(point, Vector3.right)).Any();
        }

        // Every lamp adds something to the floor below the others
        private static float GetOverlap(List<(Vector3 position, float height)> places, int index)
        {
            (Vector3 position, float height) = places[index];
            Vector3 floor = position + Vector3.down * height;
            float sum = 0f;
            foreach ((Vector3 other, float otherHeight) in places)
            {
                Vector3 toLamp = other - floor;
                float cos = Mathf.Max(0f, toLamp.normalized.y);
                sum += otherHeight * otherHeight * cos * cos / toLamp.sqrMagnitude;
            }
            return Mathf.Max(1f, sum);
        }

        // Along the way from door to door
        private static List<(Vector3, float)> FindInCorridor(Transition transition)
        {
            var places = new List<(Vector3, float)>();
            transition.EntryDoor.SetOpen(true);
            transition.ExitDoor.SetOpen(true);
            Physics.SyncTransforms();
            var surface = transition.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(GetFloor(transition.EntryDoor), out NavMeshHit from, 2f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(GetFloor(transition.ExitDoor), out NavMeshHit to, 2f, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path)) return places;

            Vector3[] corners = path.corners;
            float length = 0f;
            for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            int count = Mathf.Max(1, Mathf.RoundToInt(length / CorridorSpacing));
            for (int i = 0; i < count; i++)
            {
                Vector3 floor = PointAlong(corners, length * (i + 0.5f) / count);
                if (Physics.Raycast(floor + Vector3.up, Vector3.up, out RaycastHit hit, 50f, 1, QueryTriggerInteraction.Ignore))
                    places.Add((hit.point, hit.point.y - floor.y));
            }
            return places;
        }

        private static Vector3 GetFloor(Door door)
        {
            return door.transform.position - door.transform.forward * 0.7f + Vector3.down * (LevelPieces.DoorHeight / 2f);
        }

        private static Vector3 PointAlong(Vector3[] corners, float distance)
        {
            for (int i = 1; i < corners.Length; i++)
            {
                float part = Vector3.Distance(corners[i - 1], corners[i]);
                if (distance <= part) return Vector3.Lerp(corners[i - 1], corners[i], distance / part);
                distance -= part;
            }
            return corners[corners.Length - 1];
        }

        private static Light CreateLamp(Transform group, Vector3 ceiling, float height, float brightness)
        {
            float size = Mathf.Clamp(height * 0.12f, 0.4f, 1.6f);
            GameObject lamp = LevelPieces.Group("Lamp", group);
            lamp.transform.localPosition = ceiling + Vector3.down * 0.12f;

            GameObject shade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shade.name = "Shade";
            // Nothing can bump into a lamp
            Object.DestroyImmediate(shade.GetComponent<Collider>());
            shade.transform.SetParent(lamp.transform, false);
            shade.transform.localScale = new Vector3(size, 0.24f, size);
            var renderer = shade.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            GameObject bulb = LevelPieces.Group("Light", lamp.transform);
            bulb.transform.localPosition = Vector3.down * 0.15f;
            bulb.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var light = bulb.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = SpotAngle;
            light.innerSpotAngle = InnerSpotAngle;
            light.color = LampColor;
            // The same brightness on the floor for every height
            light.intensity = brightness * height * height;
            light.range = Mathf.Max(10f, height * 3f);
            light.shadows = LightShadows.Soft;
            return light;
        }
    }
}
