using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Level_Generation
{
    /// <summary>
    /// Lays out a floor on prefab dimensions only, without creating any objects. Mixes depth-first and breadth-first
    /// growth: every step in one direction makes the other one more likely.
    /// </summary>
    public class FloorPlanner
    {
        // Corridors start in the middle of a wall, so they enter the room bounds by half of the wall thickness
        private const float OverlapTolerance = 0.6f;

        private readonly IReadOnlyList<Room> _rooms;
        private readonly IReadOnlyList<Transition> _transitions;
        private readonly Room _perkRoom;
        private readonly int _placementAttempts;

        private FloorPlan _plan;
        private int _maxRooms;
        private float _dfsChance;
        private Queue<(PlannedRoom room, int wall)> _bfsQueue;

        public FloorPlanner(IReadOnlyList<Room> rooms, IReadOnlyList<Transition> transitions, Room perkRoom, int placementAttempts)
        {
            _rooms = rooms;
            _transitions = transitions;
            _perkRoom = perkRoom;
            _placementAttempts = placementAttempts;
        }

        /// <summary>Returns null when not all rooms fit. The layout is random, so trying again makes sense.</summary>
        public FloorPlan TryPlan(int maxRooms, Vector3 origin)
        {
            _plan = new FloorPlan();
            _maxRooms = maxRooms;
            _dfsChance = 1.0f;
            _bfsQueue = new Queue<(PlannedRoom, int)>();

            PlannedRoom startingRoom = new PlannedRoom(PickStartingRoom(), origin, Quaternion.identity, 0);
            for (int i = 0; i < startingRoom.Open.Length; i++) startingRoom.Open[i] = true;
            _plan.Rooms.Add(startingRoom);

            GenerateNeighbouringRooms(startingRoom);
            ProcessBfsQueue();

            // Fallback: if we ran out of branches but haven't reached maxRooms, open closed walls
            while (_plan.Rooms.Count < _maxRooms)
            {
                if (!TryFindFreeConnector(out PlannedRoom room, out int wall)) return null;

                if (TryPlaceRoom(room, wall, _rooms, out PlannedRoom newRoom))
                {
                    GenerateNeighbouringRooms(newRoom);
                    ProcessBfsQueue();
                }
                else
                {
                    room.Blocked[wall] = true;
                }
            }

            if (_perkRoom != null && !TryPlacePerkRoom()) return null;
            return _plan;
        }

        private Room PickStartingRoom()
        {
            List<Room> small = _rooms.Where(r => r.Category == RoomCategory.Small).ToList();
            return small.Count > 0 ? small[Random.Range(0, small.Count)] : _rooms[Random.Range(0, _rooms.Count)];
        }

        private void GenerateNeighbouringRooms(PlannedRoom room)
        {
            for (int wall = 0; wall < room.Open.Length; wall++)
            {
                if (_plan.Rooms.Count >= _maxRooms) return;
                if (!room.IsFree(wall)) continue;

                if (Random.value > _dfsChance)
                {
                    // BFS
                    _bfsQueue.Enqueue((room, wall));
                    continue;
                }

                // DFS
                if (TryPlaceRoom(room, wall, _rooms, out PlannedRoom newRoom))
                {
                    // DFS penalty
                    _dfsChance = Mathf.Clamp01(_dfsChance - 0.10f);
                    GenerateNeighbouringRooms(newRoom);
                }
                else
                {
                    room.Blocked[wall] = true;
                }
            }
        }

        private void ProcessBfsQueue()
        {
            while (_bfsQueue.Count > 0 && _plan.Rooms.Count < _maxRooms)
            {
                (PlannedRoom room, int wall) = _bfsQueue.Dequeue();
                if (!room.IsFree(wall)) continue;

                if (TryPlaceRoom(room, wall, _rooms, out PlannedRoom newRoom))
                {
                    // BFS penalty
                    _dfsChance = Mathf.Clamp01(_dfsChance + 0.15f);
                    GenerateNeighbouringRooms(newRoom);
                }
                else
                {
                    room.Blocked[wall] = true;
                }
            }
        }

        private bool TryPlaceRoom(PlannedRoom source, int sourceWall, IReadOnlyList<Room> candidates, out PlannedRoom placed)
        {
            Pose sourcePose = source.GetConnectorPose(sourceWall);

            for (int attempt = 0; attempt < _placementAttempts; attempt++)
            {
                // 1. TRANSITION
                Transition transitionPrefab = _transitions[Random.Range(0, _transitions.Count)];
                Transform transitionRoot = transitionPrefab.transform;
                Pose transitionPose = PlacementMath.Snap(
                    PlacementMath.LocalPose(transitionRoot, transitionPrefab.EntryConnector.transform), sourcePose);
                Bounds transitionBounds = LevelGeometry.PlacedBounds(
                    transitionPrefab.Bounds, transitionPose.position, transitionPose.rotation);
                if (Collides(transitionBounds)) continue;

                Pose exitLocal = PlacementMath.LocalPose(transitionRoot, transitionPrefab.ExitConnector.transform);
                Pose exitPose = new Pose(
                    transitionPose.position + transitionPose.rotation * exitLocal.position,
                    transitionPose.rotation * exitLocal.rotation);

                // 2. ROOM
                Room roomPrefab = candidates[Random.Range(0, candidates.Count)];
                List<int> openWalls = Enumerable.Range(0, roomPrefab.Walls.Count)
                    .OrderBy(_ => Random.value)
                    .Take(Random.Range(1, 4))
                    .ToList();
                int entryWall = openWalls[0];

                Pose roomPose = PlacementMath.Snap(
                    PlacementMath.LocalPose(roomPrefab.transform, roomPrefab.Walls[entryWall].GetConnector().transform), exitPose);
                PlannedRoom room = new PlannedRoom(roomPrefab, roomPose.position, roomPose.rotation, source.Depth + 1);

                // 3. COLLISION CHECK
                if (Collides(room.Bounds) || LevelGeometry.Overlap(room.Bounds, transitionBounds, OverlapTolerance)) continue;

                // 4. ACCEPT PLACEMENT
                foreach (int wall in openWalls) room.Open[wall] = true;
                room.Used[entryWall] = true;
                source.Used[sourceWall] = true;

                _plan.Rooms.Add(room);
                _plan.Transitions.Add(new PlannedTransition
                {
                    Prefab = transitionPrefab,
                    Position = transitionPose.position,
                    Rotation = transitionPose.rotation,
                    Bounds = transitionBounds,
                    From = source,
                    FromWall = sourceWall,
                    To = room,
                    ToWall = entryWall
                });
                placed = room;
                return true;
            }

            placed = null;
            return false; // Give up on this branch
        }

        // The perk machine ends the floor, so it goes as far from the start as possible
        private bool TryPlacePerkRoom()
        {
            Room[] candidates = { _perkRoom };

            foreach (PlannedRoom room in _plan.Rooms.OrderByDescending(r => r.Depth).ThenBy(_ => Random.value).ToList())
            {
                if (room == _plan.StartRoom && _plan.Rooms.Count > 1) continue;

                foreach (int wall in Enumerable.Range(0, room.Open.Length).OrderBy(_ => Random.value))
                {
                    if (room.Used[wall] || !TryPlaceRoom(room, wall, candidates, out PlannedRoom perkRoom)) continue;

                    room.Open[wall] = true;
                    _plan.PerkRoom = perkRoom;
                    return true;
                }
            }
            return false;
        }

        private bool Collides(Bounds bounds)
        {
            return _plan.Rooms.Any(r => LevelGeometry.Overlap(r.Bounds, bounds, OverlapTolerance)) ||
                   _plan.Transitions.Any(t => LevelGeometry.Overlap(t.Bounds, bounds, OverlapTolerance));
        }

        private bool TryFindFreeConnector(out PlannedRoom foundRoom, out int foundWall)
        {
            List<PlannedRoom> shuffled = _plan.Rooms.OrderBy(_ => Random.value).ToList();

            foreach (bool alreadyOpen in new[] { true, false })
            {
                foreach (PlannedRoom room in shuffled)
                {
                    for (int wall = 0; wall < room.Open.Length; wall++)
                    {
                        if (room.Used[wall] || room.Blocked[wall] || room.Open[wall] != alreadyOpen) continue;

                        room.Open[wall] = true;
                        foundRoom = room;
                        foundWall = wall;
                        return true;
                    }
                }
            }

            foundRoom = null;
            foundWall = -1;
            return false;
        }
    }
}
