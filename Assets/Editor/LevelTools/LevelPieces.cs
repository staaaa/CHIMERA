using System.Collections.Generic;
using System.Linq;
using Level_Generation;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace LevelTools
{
    /// <summary>Building blocks shared by rooms and corridors. Everything is an editable ProBuilder mesh.</summary>
    public static class LevelPieces
    {
        public const string FloorTag = "Floor";
        public const string WallTag = "Wall";

        public const float DoorWidth = 2f;
        public const float DoorHeight = 3f;
        public const float WallThickness = 1f;

        private const float StepHeight = 0.25f;
        // The map marker sprite is smaller than one unit
        private const float MapMarkerScale = 1.59f;
        private const int MinimapLayer = 6;

        private static Material _levelMaterial;

        public static Material LevelMaterial
        {
            get
            {
                if (_levelMaterial == null)
                {
                    var room = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PREFABS/Room01.prefab");
                    _levelMaterial = room.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
                }
                return _levelMaterial;
            }
        }

        public static Bounds Box(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
            return bounds;
        }

        public static GameObject Group(string name, Transform parent)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group;
        }

        /// <summary>One mesh made of boxes given in the space of the parent.</summary>
        public static GameObject Boxes(string name, Transform parent, string tag, IReadOnlyList<Bounds> boxes, bool withCollider = true)
        {
            Bounds all = boxes[0];
            foreach (Bounds box in boxes) all.Encapsulate(box);

            var positions = new List<Vector3>();
            var faces = new List<Face>();
            foreach (Bounds box in boxes) AddBox(box, all.center, positions, faces);

            return CreateMesh(name, parent, tag, all.center, positions, faces, withCollider);
        }

        public static GameObject Boxes(string name, Transform parent, string tag, params Bounds[] boxes)
        {
            return Boxes(name, parent, tag, (IReadOnlyList<Bounds>)boxes);
        }

        /// <summary>
        /// Visible steps with a smooth invisible ramp, so that the player and enemies can simply walk up.
        /// </summary>
        /// <param name="bottom">Middle of the lower edge.</param>
        /// <param name="direction">Horizontal direction of going up, along X or Z.</param>
        public static GameObject Stairs(string name, Transform parent, Vector3 bottom, Vector3 direction, float run, float rise,
            float width, bool visibleSteps = true)
        {
            GameObject stairs = Group(name, parent);
            Vector3 side = Vector3.Cross(Vector3.up, direction) * (width * 0.5f);

            if (visibleSteps)
            {
                int count = Mathf.CeilToInt(rise / StepHeight);
                var steps = new List<Bounds>();
                for (int i = 0; i < count; i++)
                {
                    var step = new Bounds(bottom + direction * (run * i / count) + Vector3.up * (rise * i / count) - side, Vector3.zero);
                    step.Encapsulate(bottom + direction * run + Vector3.up * (rise * (i + 1) / count) + side);
                    steps.Add(step);
                }
                Boxes("Steps", stairs.transform, FloorTag, steps, false);
            }

            Vector3 top = bottom + direction * run + Vector3.up * rise;
            Vector3 back = bottom + direction * run;
            var positions = new List<Vector3>();
            var faces = new List<Face>();
            AddQuad(positions, faces, bottom - side, bottom + side, top - side, top + side, Vector3.up);
            AddQuad(positions, faces, back - side, back + side, top - side, top + side, direction);
            AddQuad(positions, faces, bottom - side, bottom + side, back - side, back + side, Vector3.down);
            AddTriangle(positions, faces, bottom - side, back - side, top - side, -side);
            AddTriangle(positions, faces, bottom + side, back + side, top + side, side);

            GameObject ramp = CreateMesh("Ramp", stairs.transform, FloorTag, Vector3.zero, positions, faces, true);
            ramp.GetComponent<MeshRenderer>().enabled = !visibleSteps;
            return stairs;
        }

        public static void MapMarker(Transform root, Vector3 center, Vector2 size, string sourcePrefab, string sourceName)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePrefab).transform.Find(sourceName);
            var marker = Object.Instantiate(source.gameObject, root);
            marker.name = sourceName;
            marker.layer = MinimapLayer;
            marker.transform.localPosition = center;
            marker.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            marker.transform.localScale = new Vector3(size.x * MapMarkerScale, size.y * MapMarkerScale, 1f);
        }

        public static Connector CreateConnector(string name, Transform parent, Vector3 position, Vector3 forward)
        {
            GameObject connector = Group(name, parent);
            connector.transform.localPosition = position;
            connector.transform.localRotation = Quaternion.LookRotation(forward);
            return connector.AddComponent<Connector>();
        }

        public static Door CreateDoor(string name, Transform parent, Vector3 position, Vector3 forward)
        {
            GameObject door = Group(name, parent);
            door.transform.localPosition = position;
            door.transform.localRotation = Quaternion.LookRotation(forward);
            GameObject panel = Boxes("Panel", door.transform, "Untagged",
                Box(-DoorWidth / 2f, DoorWidth / 2f, -DoorHeight / 2f, DoorHeight / 2f, -0.15f, 0.15f));
            panel.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/RED.mat");

            var component = door.AddComponent<Door>();
            SetReference(component, "panel", panel);
            return component;
        }

        public static void SetReference(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateMesh(string name, Transform parent, string tag, Vector3 position, List<Vector3> positions,
            List<Face> faces, bool withCollider)
        {
            ProBuilderMesh mesh = ProBuilderMesh.Create(positions, faces);
            mesh.ToMesh();
            mesh.Refresh();

            GameObject result = mesh.gameObject;
            result.name = name;
            result.tag = tag;
            result.transform.SetParent(parent, false);
            result.transform.localPosition = position;
            result.GetComponent<MeshRenderer>().sharedMaterial = LevelMaterial;
            if (withCollider) result.AddComponent<MeshCollider>().sharedMesh = result.GetComponent<MeshFilter>().sharedMesh;
            return result;
        }

        private static void AddBox(Bounds box, Vector3 origin, List<Vector3> positions, List<Face> faces)
        {
            Vector3 center = box.center - origin;
            foreach (Vector3 normal in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                Vector3 u = Mathf.Abs(normal.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(normal, u);
                Vector3 middle = center + Vector3.Scale(normal, box.extents);
                Vector3 du = Vector3.Scale(u, box.extents);
                Vector3 dv = Vector3.Scale(v, box.extents);
                AddQuad(positions, faces, middle - du - dv, middle + du - dv, middle - du + dv, middle + du + dv, normal);
            }
        }

        // Corners go in rows: a b, c d. The winding is chosen so that the face looks towards the outward vector
        private static void AddQuad(List<Vector3> positions, List<Face> faces, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            int i = positions.Count;
            positions.AddRange(new[] { a, b, c, d });
            bool flip = Vector3.Dot(Vector3.Cross(c - a, b - a), outward) < 0f;
            faces.Add(new Face(flip
                ? new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2 }
                : new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 }));
        }

        private static void AddTriangle(List<Vector3> positions, List<Face> faces, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            int i = positions.Count;
            positions.AddRange(new[] { a, b, c });
            bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f;
            faces.Add(new Face(flip ? new[] { i, i + 2, i + 1 } : new[] { i, i + 1, i + 2 }));
        }
    }
}
