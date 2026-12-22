using System.Collections.Generic;
using System.IO;
using System.Linq;
using Level_Generation;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace LevelTools
{
    public enum Side
    {
        ZMinus,
        ZPlus,
        XMinus,
        XPlus
    }

    /// <summary>Where the stairs to a raised door go down.</summary>
    public enum StairsTo
    {
        /// <summary>The door is level with the floor in front of it.</summary>
        None,
        Inward,
        /// <summary>Along the wall, towards smaller X or Z.</summary>
        AlongMinus,
        /// <summary>Along the wall, towards bigger X or Z.</summary>
        AlongPlus
    }

    /// <summary>
    /// Builds a room prefab. The origin is in the middle of the floor, dimensions are inner ones.
    /// Every door is 2x3 m, its connector is in the middle of the opening and of the wall thickness.
    /// </summary>
    public class RoomBuilder
    {
        public const string Folder = "Assets/PREFABS/Rooms";
        public const string NavMeshFolder = Folder + "/NavMesh";

        private const float StairsRunPerRise = 1.7f;
        private const float LandingWidth = 4f;
        private const float LandingDepth = 3f;
        private const float StairsWidth = 3f;

        private class DoorSpec
        {
            public Side Face;
            public float Offset;
            public float Sill;
        }

        private readonly string _name;
        private readonly RoomCategory _category;
        private readonly float _width;
        private readonly float _height;
        private readonly float _depth;
        private readonly int _groundSpawns;
        private readonly int _flyingSpawns;
        private readonly GameObject _root;
        private readonly Transform _interior;
        private readonly List<DoorSpec> _doors = new List<DoorSpec>();

        public Transform Root => _root.transform;

        public RoomBuilder(string name, RoomCategory category, float width, float height, float depth, int groundSpawns, int flyingSpawns)
        {
            _name = name;
            _category = category;
            _width = width;
            _height = height;
            _depth = depth;
            _groundSpawns = groundSpawns;
            _flyingSpawns = flyingSpawns;
            _root = new GameObject(name) { tag = "Room" };
            _interior = LevelPieces.Group("Interior", _root.transform).transform;
        }

        /// <param name="offset">Position along the wall, 0 is its middle.</param>
        /// <param name="sill">Height of the door above the room floor.</param>
        /// <param name="floorHeight">Height of the platform that the stairs to the door start from.</param>
        public RoomBuilder Door(Side face, float offset, float sill = 0f, StairsTo stairs = StairsTo.None, float floorHeight = 0f)
        {
            _doors.Add(new DoorSpec { Face = face, Offset = offset, Sill = sill });
            if (stairs == StairsTo.None) return this;

            Landing(_interior, face, HalfSize(face), offset, sill, stairs, floorHeight);
            return this;
        }

        public static void Landing(Transform parent, Side face, float wallDistance, float offset, float sill, StairsTo stairs, float floorHeight)
        {
            Vector3 outward = Normal(face);
            Vector3 along = Along(face);
            Vector3 atWall = outward * wallDistance + along * offset;
            float rise = sill - floorHeight;
            float run = rise * StairsRunPerRise;

            var landing = new Bounds(atWall - along * (LandingWidth / 2f) + Vector3.up * floorHeight, Vector3.zero);
            landing.Encapsulate(atWall + along * (LandingWidth / 2f) - outward * LandingDepth + Vector3.up * sill);
            LevelPieces.Boxes("Landing", parent, LevelPieces.FloorTag, landing);

            Vector3 bottom;
            Vector3 up;
            float width;
            if (stairs == StairsTo.Inward)
            {
                bottom = atWall - outward * (LandingDepth + run);
                up = outward;
                width = LandingWidth;
            }
            else
            {
                float sign = stairs == StairsTo.AlongPlus ? 1f : -1f;
                bottom = atWall - outward * (LandingDepth - StairsWidth / 2f) + along * (sign * (LandingWidth / 2f + run));
                up = -along * sign;
                width = StairsWidth;
            }
            LevelPieces.Stairs("Stairs", parent, bottom + Vector3.up * floorHeight, up, run, rise, width);
        }

        /// <summary>A solid block to stand on.</summary>
        public RoomBuilder Platform(float x0, float x1, float z0, float z1, float top, float bottom = 0f)
        {
            LevelPieces.Boxes("Platform", _interior, LevelPieces.FloorTag, LevelPieces.Box(x0, x1, bottom, top, z0, z1));
            return this;
        }

        /// <summary>A pillar or a filled corner, from the floor to the ceiling.</summary>
        public RoomBuilder Column(float x0, float x1, float z0, float z1)
        {
            LevelPieces.Boxes("Column", _interior, LevelPieces.WallTag, LevelPieces.Box(x0, x1, 0f, _height, z0, z1));
            return this;
        }

        /// <param name="x">Middle of the upper edge.</param>
        /// <param name="z">Middle of the upper edge.</param>
        /// <param name="up">Direction of going up.</param>
        public RoomBuilder Stairs(float x, float z, Vector3 up, float bottom, float top, float width)
        {
            float run = (top - bottom) * StairsRunPerRise;
            LevelPieces.Stairs("Stairs", _interior, new Vector3(x, bottom, z) - up * run, up, run, top - bottom, width);
            return this;
        }

        public Room Build()
        {
            Transform bounds = LevelPieces.Group("Bounds", _root.transform).transform;
            bounds.SetAsFirstSibling();
            float x = _width / 2f + LevelPieces.WallThickness;
            float z = _depth / 2f + LevelPieces.WallThickness;

            LevelPieces.Boxes("Floor", bounds, LevelPieces.FloorTag, LevelPieces.Box(-x, x, -1f, 0f, -z, z));
            LevelPieces.Boxes("Roof", bounds, LevelPieces.WallTag, LevelPieces.Box(-x, x, _height, _height + 1f, -z, z));

            var walls = new List<Wall>();
            foreach (Side face in new[] { Side.ZMinus, Side.ZPlus, Side.XMinus, Side.XPlus }) walls.AddRange(BuildFace(face, bounds));

            var box = _root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, _height / 2f, 0f);
            box.size = new Vector3(2f * x, _height + 2f, 2f * z);

            var room = _root.AddComponent<Room>();
            SetupRoom(room, _category, walls);
            LevelPieces.MapMarker(_root.transform, Vector3.zero, new Vector2(2f * x, 2f * z), "Assets/PREFABS/Room01.prefab", "MAP MARKER");
            return room;
        }

        /// <summary>Bakes the NavMesh, places spawn points and saves the prefab.</summary>
        public void Save()
        {
            Room room = Build();
            Finish(room, new Vector3(_width, _height, _depth), _groundSpawns, _flyingSpawns, $"{Folder}/{_name}.prefab");
        }

        public static void SetupRoom(Room room, RoomCategory category, List<Wall> walls)
        {
            var serialized = new SerializedObject(room);
            serialized.FindProperty("category").enumValueIndex = (int)category;
            if (walls != null)
            {
                SerializedProperty list = serialized.FindProperty("walls");
                list.arraySize = walls.Count;
                for (int i = 0; i < walls.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = walls[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (room.GetComponent<RoomEncounter>() == null) room.gameObject.AddComponent<RoomEncounter>();
        }

        public static void Finish(Room room, Vector3 innerSize, int groundSpawns, int flyingSpawns, string path)
        {
            BakeNavMesh(room, innerSize);
            SpawnPointPlacer.Place(room, innerSize, groundSpawns, flyingSpawns);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            PrefabUtility.SaveAsPrefabAsset(room.gameObject, path);
            Object.DestroyImmediate(room.gameObject);
        }

        public static void BakeNavMesh(Room room, Vector3 innerSize)
        {
            Physics.SyncTransforms();
            if (!room.TryGetComponent(out NavMeshSurface surface)) surface = room.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = 1;
            // Without the roof and the outside of walls
            surface.center = new Vector3(0f, innerSize.y / 2f - 0.25f, 0f);
            surface.size = innerSize;
            surface.BuildNavMesh();

            Directory.CreateDirectory(NavMeshFolder);
            string path = $"{NavMeshFolder}/{room.name}.asset";
            surface.navMeshData.name = room.name;
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surface.navMeshData, path);
            EditorUtility.SetDirty(surface);
        }

        public static Vector3 Normal(Side face)
        {
            return face switch
            {
                Side.ZMinus => Vector3.back,
                Side.ZPlus => Vector3.forward,
                Side.XMinus => Vector3.left,
                _ => Vector3.right
            };
        }

        private static Vector3 Along(Side face) => face == Side.ZMinus || face == Side.ZPlus ? Vector3.right : Vector3.forward;

        private float HalfSize(Side face) => (face == Side.ZMinus || face == Side.ZPlus ? _depth : _width) / 2f;

        // A face with a few doors is divided into parts, because one Wall holds one door
        private IEnumerable<Wall> BuildFace(Side face, Transform parent)
        {
            Vector3 outward = Normal(face);
            Vector3 along = Along(face);
            bool isX = face == Side.XMinus || face == Side.XPlus;
            // Walls along Z cover the corners
            float half = isX ? _depth / 2f + LevelPieces.WallThickness : _width / 2f;
            float inner = HalfSize(face);

            Bounds Part(float from, float to, float y0, float y1)
            {
                var part = new Bounds(outward * inner + along * from + Vector3.up * y0, Vector3.zero);
                part.Encapsulate(outward * (inner + LevelPieces.WallThickness) + along * to + Vector3.up * y1);
                return part;
            }

            List<DoorSpec> doors = _doors.Where(d => d.Face == face).OrderBy(d => d.Offset).ToList();
            if (doors.Count == 0)
            {
                LevelPieces.Boxes($"Wall {face}", parent, LevelPieces.WallTag, Part(-half, half, 0f, _height));
                yield break;
            }

            for (int i = 0; i < doors.Count; i++)
            {
                DoorSpec door = doors[i];
                float from = i == 0 ? -half : (doors[i - 1].Offset + door.Offset) / 2f;
                float to = i == doors.Count - 1 ? half : (door.Offset + doors[i + 1].Offset) / 2f;
                float left = door.Offset - LevelPieces.DoorWidth / 2f;
                float right = door.Offset + LevelPieces.DoorWidth / 2f;
                float top = door.Sill + LevelPieces.DoorHeight;

                GameObject wall = LevelPieces.Group($"Wall {face} {i + 1}", parent);
                GameObject open = LevelPieces.Boxes("Open", wall.transform, LevelPieces.WallTag,
                    Part(from, left, 0f, _height), Part(right, to, 0f, _height), Part(left, right, top, _height));
                GameObject closed = LevelPieces.Boxes("Closed", wall.transform, LevelPieces.WallTag, Part(from, to, 0f, _height));

                if (door.Sill > 0f)
                {
                    GameObject threshold = LevelPieces.Boxes("Threshold", wall.transform, LevelPieces.FloorTag, Part(left, right, 0f, door.Sill));
                    threshold.transform.SetParent(open.transform, true);
                }

                Vector3 position = outward * (inner + LevelPieces.WallThickness / 2f) + along * door.Offset +
                                   Vector3.up * (door.Sill + LevelPieces.DoorHeight / 2f);
                Connector connector = LevelPieces.CreateConnector("Connector", wall.transform, position, outward);
                connector.transform.SetParent(open.transform, true);
                closed.SetActive(false);

                var component = wall.AddComponent<Wall>();
                LevelPieces.SetReference(component, "openWall", open);
                LevelPieces.SetReference(component, "closedWall", closed);
                LevelPieces.SetReference(component, "connector", connector);
                yield return component;
            }
        }
    }
}
