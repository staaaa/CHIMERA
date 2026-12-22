using System;
using System.Collections.Generic;
using System.Linq;
using Level_Generation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LevelTools
{
    /// <summary>
    /// Builds a corridor prefab from its free space: walls, floor and roof 1 m thick are added around it.
    /// Coordinates are whole meters. The entry is at z = 0 in the middle of x = 0, the floor there is at y = 0.
    /// </summary>
    public class TransitionBuilder
    {
        public const string Folder = "Assets/PREFABS";

        private readonly string _name;
        private readonly GameObject _root;
        private readonly HashSet<Vector3Int> _free = new HashSet<Vector3Int>();
        private Vector3 _exitFloor;
        private Vector3 _exitDirection;

        public TransitionBuilder(string name)
        {
            _name = name;
            _root = new GameObject(name);
        }

        public TransitionBuilder Free(int x0, int x1, int y0, int y1, int z0, int z1)
        {
            for (int x = x0; x < x1; x++)
            for (int y = y0; y < y1; y++)
            for (int z = z0; z < z1; z++)
                _free.Add(new Vector3Int(x, y, z));
            return this;
        }

        public TransitionBuilder Stairs(Vector3 bottom, Vector3 direction, float run, float rise, float width, bool visibleSteps)
        {
            LevelPieces.Stairs(visibleSteps ? "Stairs" : "Slope", _root.transform, bottom, direction, run, rise, width, visibleSteps);
            return this;
        }

        public TransitionBuilder Pillar(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            LevelPieces.Boxes("Pillar", _root.transform, LevelPieces.WallTag, LevelPieces.Box(x0, x1, y0, y1, z0, z1));
            return this;
        }

        /// <param name="floor">Middle of the floor edge at the exit.</param>
        public TransitionBuilder Exit(Vector3 floor, Vector3 direction)
        {
            _exitFloor = floor;
            _exitDirection = direction;
            return this;
        }

        public void Save()
        {
            Vector3 toCenter = Vector3.up * (LevelPieces.DoorHeight / 2f);
            BuildShell(out Bounds bounds);
            Finish(_root, bounds, toCenter, Vector3.back, _exitFloor + toCenter, _exitDirection);
            LevelPieces.MapMarker(_root.transform, new Vector3(bounds.center.x, 0f, bounds.center.z),
                new Vector2(bounds.size.x, bounds.size.z), "Assets/PREFABS/Transition01.prefab", "Map");
            PrefabUtility.SaveAsPrefabAsset(_root, $"{Folder}/{_name}.prefab");
            Object.DestroyImmediate(_root);
        }

        private static void Finish(GameObject root, Bounds bounds, Vector3 entry, Vector3 entryDirection, Vector3 exit, Vector3 exitDirection)
        {
            var transition = root.AddComponent<Transition>();
            LevelPieces.SetReference(transition, "entryConnector",
                LevelPieces.CreateConnector("EntryCon", root.transform, entry, entryDirection));
            LevelPieces.SetReference(transition, "exitConnector",
                LevelPieces.CreateConnector("ExitCon", root.transform, exit, exitDirection));
            AddDoorsAndBounds(transition, bounds);
        }

        /// <summary>Doors in both connectors and a trigger with the size of the corridor.</summary>
        public static void AddDoorsAndBounds(Transition transition, Bounds bounds)
        {
            Transform root = transition.transform;
            foreach ((string field, string name, Connector connector) in new[]
                     {
                         ("entryDoor", "EntryDoor", transition.EntryConnector),
                         ("exitDoor", "ExitDoor", transition.ExitConnector)
                     })
            {
                Transform t = connector.transform;
                LevelPieces.SetReference(transition, field,
                    LevelPieces.CreateDoor(name, root, root.InverseTransformPoint(t.position), root.InverseTransformDirection(t.forward)));
            }

            var box = root.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = bounds.center;
            box.size = bounds.size;
        }

        private void BuildShell(out Bounds bounds)
        {
            var floor = new HashSet<Vector3Int>();
            var walls = new HashSet<Vector3Int>();

            foreach (Vector3Int cell in _free)
            {
                for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                for (int z = -1; z <= 1; z++)
                {
                    Vector3Int candidate = cell + new Vector3Int(x, y, z);
                    if (_free.Contains(candidate) || IsBehindDoor(candidate)) continue;
                    if (_free.Contains(candidate + Vector3Int.up)) floor.Add(candidate);
                    else walls.Add(candidate);
                }
            }

            List<Bounds> floorBoxes = Merge(floor);
            List<Bounds> wallBoxes = Merge(walls);
            LevelPieces.Boxes("Floor", _root.transform, LevelPieces.FloorTag, floorBoxes);
            LevelPieces.Boxes("Walls", _root.transform, LevelPieces.WallTag, wallBoxes);

            bounds = floorBoxes[0];
            foreach (Bounds box in floorBoxes.Concat(wallBoxes)) bounds.Encapsulate(box);
        }

        private bool IsBehindDoor(Vector3Int cell)
        {
            Vector3 center = cell + Vector3.one * 0.5f;
            return center.z < 0f || Vector3.Dot(center - _exitFloor, _exitDirection) > 0f;
        }

        // Joins cells into boxes, along X first, then Z, then Y
        private static List<Bounds> Merge(HashSet<Vector3Int> cells)
        {
            var left = new HashSet<Vector3Int>(cells);
            var boxes = new List<Bounds>();

            foreach (Vector3Int start in cells.OrderBy(c => c.y).ThenBy(c => c.z).ThenBy(c => c.x))
            {
                if (!left.Contains(start)) continue;

                Vector3Int size = Vector3Int.one;
                foreach (int axis in new[] { 0, 2, 1 })
                {
                    while (true)
                    {
                        Vector3Int bigger = size;
                        bigger[axis]++;
                        if (!Cells(start, bigger).All(left.Contains)) break;
                        size = bigger;
                    }
                }

                foreach (Vector3Int cell in Cells(start, size)) left.Remove(cell);
                boxes.Add(new Bounds(start + (Vector3)size * 0.5f, size));
            }
            return boxes;
        }

        private static IEnumerable<Vector3Int> Cells(Vector3Int start, Vector3Int size)
        {
            for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
            for (int z = 0; z < size.z; z++)
                yield return start + new Vector3Int(x, y, z);
        }
    }

    public static class TransitionCatalog
    {
        public static IEnumerable<Func<TransitionBuilder>> All()
        {
            yield return () => new TransitionBuilder("Transition03 Turn Left")
                .Free(-1, 1, 0, 3, 0, 14)
                .Free(-14, 1, 0, 3, 12, 14)
                .Exit(new Vector3(-14, 0, 13), Vector3.left);

            yield return () => new TransitionBuilder("Transition04 Turn Right")
                .Free(-1, 1, 0, 3, 0, 14)
                .Free(-1, 14, 0, 3, 12, 14)
                .Exit(new Vector3(14, 0, 13), Vector3.right);

            yield return () => new TransitionBuilder("Transition05 Stairs Up")
                .Free(-1, 1, 0, 3, 0, 3)
                .Free(-1, 1, 0, 8, 3, 12)
                .Free(-1, 1, 5, 8, 12, 15)
                .Stairs(new Vector3(0, 0, 3), Vector3.forward, 9, 5, 2, true)
                .Exit(new Vector3(0, 5, 15), Vector3.forward);

            yield return () => new TransitionBuilder("Transition06 Ramp")
                .Free(-2, 2, 0, 4, 2, 4)
                .Free(-1, 1, 0, 3, 0, 2)
                .Free(-2, 2, 0, 7, 4, 13)
                .Free(-1, 1, 3, 6, 13, 16)
                .Stairs(new Vector3(0, 0, 4), Vector3.forward, 9, 3, 4, false)
                .Exit(new Vector3(0, 3, 16), Vector3.forward);

            yield return () => new TransitionBuilder("Transition07 Zigzag")
                .Free(-1, 1, 0, 3, 0, 7)
                .Free(-1, 9, 0, 3, 5, 7)
                .Free(7, 9, 0, 3, 5, 14)
                .Free(-1, 9, 0, 3, 12, 14)
                .Free(-1, 1, 0, 3, 12, 19)
                .Exit(new Vector3(0, 0, 19), Vector3.forward);

            yield return () => new TransitionBuilder("Transition08 Hall")
                .Free(-1, 1, 0, 3, 0, 2)
                .Free(-5, 5, 0, 5, 2, 16)
                .Free(-1, 1, 0, 3, 16, 18)
                .Pillar(-3, -2, 0, 5, 6, 7)
                .Pillar(2, 3, 0, 5, 6, 7)
                .Pillar(-3, -2, 0, 5, 11, 12)
                .Pillar(2, 3, 0, 5, 11, 12)
                .Exit(new Vector3(0, 0, 18), Vector3.forward);
        }
    }
}
