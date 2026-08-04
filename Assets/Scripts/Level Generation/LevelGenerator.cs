using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Level_Generation
{
    public class LevelGenerator:MonoBehaviour
    {
        [SerializeField] private List<Room> roomsPrefabs;
        [SerializeField] private List<Transition> transitionPrefabs;

        private int _roomCount;
        private float _dfsChance;
        private float _bfsChance;
        private Queue<Connector> _bfsQueue;
        private List<Room> _allRooms;
        private HashSet<Connector> _blockedConnectors;

        private void Awake()
        {
            GenerateLevel(2);
        }

        public void GenerateLevel(int maxRooms)
        {
            _roomCount = 1;
            _dfsChance = 1.0f;
            _bfsChance = 0.0f;
            _bfsQueue = new Queue<Connector>();
            _allRooms = new List<Room>();
            _blockedConnectors = new HashSet<Connector>();

            Room startingRoom = Instantiate(roomsPrefabs[Random.Range(0, roomsPrefabs.Count)], transform);
            startingRoom.name = "Starting Room";
            startingRoom.transform.localPosition = Vector3.zero;
            startingRoom.RandomizeOpenings(int.MaxValue);
            _allRooms.Add(startingRoom);

            GenerateNeighbouringRooms(startingRoom, maxRooms);
            ProcessBfsQueue(maxRooms);

            // Fallback loop: if we ran out of branches (dead ends or collisions) but haven't reached maxRooms, force generation!
            int emergencyBreak = 0;
            while (_roomCount < maxRooms && emergencyBreak < 1000)
            {
                emergencyBreak++;

                Connector availableConnector = FindUnusedOpenConnector();
                
                if (availableConnector == null)
                {
                    availableConnector = ForceOpenRandomClosedWall();
                }

                // If completely boxed in and no closed walls left (very rare), break to avoid infinite loop
                if (availableConnector == null)
                {
                    Debug.LogWarning($"Level generator got stuck at {_roomCount}/{maxRooms} rooms. No more walls to open.");
                    break;
                }

                if (TryPlaceRoom(availableConnector, out Room newRoom, out Transition newTransition))
                {
                    _roomCount++;
                    _allRooms.Add(newRoom);
                    
                    GenerateNeighbouringRooms(newRoom, maxRooms);
                    ProcessBfsQueue(maxRooms);
                }
                else
                {
                    _blockedConnectors.Add(availableConnector);
                }
            }

            // Cleanup unused connectors
            foreach (Room room in _allRooms)
            {
                room.CloseUnusedOpenings();
            }
        }

        private void GenerateNeighbouringRooms(Room room, int maxRooms)
        {
            if (_roomCount >= maxRooms) return;

            List<Connector> connectors = room.GetActiveConnectors();

            foreach (Connector connector in connectors)
            {
                if (connector.isUsed || _blockedConnectors.Contains(connector)) continue;
                if (_roomCount >= maxRooms) break;

                float roll = Random.value;
                if (roll <= _dfsChance) 
                {
                    // DFS
                    if (TryPlaceRoom(connector, out Room newRoom, out Transition newTransition))
                    {
                        _roomCount++;
                        _allRooms.Add(newRoom);
                        
                        // DFS penalty
                        _dfsChance -= 0.10f;
                        _bfsChance += 0.10f;
                        ClampChances();
                        
                        GenerateNeighbouringRooms(newRoom, maxRooms);
                    }
                    else
                    {
                        _blockedConnectors.Add(connector);
                    }
                }
                else 
                {
                    // BFS
                    _bfsQueue.Enqueue(connector);
                }
            }
        }

        private void ProcessBfsQueue(int maxRooms)
        {
            while(_bfsQueue.Count > 0 && _roomCount < maxRooms)
            {
                Connector connector = _bfsQueue.Dequeue();
                if (connector.isUsed || _blockedConnectors.Contains(connector)) continue;

                if (TryPlaceRoom(connector, out Room newRoom, out Transition newTransition))
                {
                    _roomCount++;
                    _allRooms.Add(newRoom);
                    
                    // BFS penalty
                    _bfsChance -= 0.15f;
                    _dfsChance += 0.15f;
                    ClampChances();
                    
                    GenerateNeighbouringRooms(newRoom, maxRooms);
                }
                else
                {
                    _blockedConnectors.Add(connector);
                }
            }
        }

        private bool TryPlaceRoom(Connector sourceConnector, out Room placedRoom, out Transition placedTransition)
        {
            placedRoom = null;
            placedTransition = null;

            for (int i = 0; i < 5; i++)
            {
                // 1. CREATE TRANSITION
                Transition newTransition = Instantiate(transitionPrefabs[Random.Range(0, transitionPrefabs.Count)], transform);
                SnapToConnector(newTransition.transform, newTransition.EntryConnector.transform, sourceConnector.transform);

                // 2. CREATE NEW ROOM
                Room newRoom = Instantiate(roomsPrefabs[Random.Range(0, roomsPrefabs.Count)], transform);
                newRoom.RandomizeOpenings(Random.Range(1, 4));

                List<Connector> newRoomConnectors = newRoom.GetActiveConnectors();
                if (newRoomConnectors.Count == 0)
                {
                    newRoom.gameObject.SetActive(false);
                    newTransition.gameObject.SetActive(false);
                    Destroy(newRoom.gameObject);
                    Destroy(newTransition.gameObject);
                    continue;
                }

                Connector entryPointOnNewRoom = newRoomConnectors[Random.Range(0, newRoomConnectors.Count)];
                SnapToConnector(newRoom.transform, entryPointOnNewRoom.transform, newTransition.ExitConnector.transform);

                // 3. COLLISION CHECK
                Physics.SyncTransforms(); // Ensure physics engine knows about the new positions

                if (DoesRoomCollide(newRoom))
                {
                    // Collision detected! Clean up and retry.
                    newRoom.gameObject.SetActive(false);
                    newTransition.gameObject.SetActive(false);
                    Destroy(newRoom.gameObject);
                    Destroy(newTransition.gameObject);
                    continue;
                }

                // 4. ACCEPT PLACEMENT
                sourceConnector.isUsed = true;
                newTransition.EntryConnector.isUsed = true;
                newTransition.ExitConnector.isUsed = true;
                entryPointOnNewRoom.isUsed = true;

                placedRoom = newRoom;
                placedTransition = newTransition;
                return true;
            }

            return false; // Failed 5 times, give up on this branch
        }

        private bool DoesRoomCollide(Room newRoom)
        {
            BoxCollider box = newRoom.GetComponent<BoxCollider>();
            if (box == null) 
            {
                Debug.LogWarning($"Room {newRoom.gameObject.name} does not have a BoxCollider! Collision check skipped.", newRoom);
                return false; 
            }

            Vector3 center = newRoom.transform.TransformPoint(box.center);
            // Slightly reduce the size to allow adjacent walls to touch without triggering collision
            Vector3 halfExtents = (box.size / 2.0f) * 0.98f;

            Collider[] hits = Physics.OverlapBox(center, halfExtents, newRoom.transform.rotation);

            foreach (Collider hit in hits)
            {
                // If we hit something that is part of a room, and it's not our newly generated room
                Room hitRoom = hit.GetComponentInParent<Room>();
                if (hitRoom != null && hitRoom != newRoom)
                {
                    return true; // Collision detected
                }
            }

            return false;
        }

        private Connector FindUnusedOpenConnector()
        {
            List<Room> shuffledRooms = _allRooms.OrderBy(_ => Random.value).ToList();

            foreach (Room room in shuffledRooms)
            {
                foreach (Connector conn in room.GetActiveConnectors())
                {
                    if (!conn.isUsed && !_blockedConnectors.Contains(conn))
                    {
                        return conn;
                    }
                }
            }
            return null;
        }

        private Connector ForceOpenRandomClosedWall()
        {
            List<Room> shuffledRooms = _allRooms.OrderBy(_ => Random.value).ToList();

            foreach (Room room in shuffledRooms)
            {
                Connector conn = room.ForceOpenRandomClosedWall();
                if (conn != null) return conn;
            }
            return null;
        }

        private void ClampChances()
        {
            _dfsChance = Mathf.Clamp01(_dfsChance);
            _bfsChance = Mathf.Clamp01(_bfsChance);
        }

        public static void SnapToConnector(Transform objToMove, Transform itsConnector, Transform targetConnector)
        {
            Vector3 currentForwardFlat = Vector3.ProjectOnPlane(itsConnector.forward, Vector3.up).normalized;
            Vector3 targetForwardFlat = Vector3.ProjectOnPlane(-targetConnector.forward, Vector3.up).normalized;

            float angle = Vector3.SignedAngle(currentForwardFlat, targetForwardFlat, Vector3.up);
            Quaternion yawRotation = Quaternion.AngleAxis(angle, Vector3.up);

            objToMove.rotation = yawRotation * objToMove.rotation;
            
            Vector3 offset = targetConnector.position - itsConnector.position;
            objToMove.position += offset;
        }
    }
}