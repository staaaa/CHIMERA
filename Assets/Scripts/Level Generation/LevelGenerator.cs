using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;


//TODO
//1. ROOMS SOMETIMES OVERLAP EACH OTHER
//2. THE GENERATOR TENDS TO CREATE LONG LEVELS WITH ONE PATH WITH LITTLE BRANCHING
//3. SOMETIME ROOMS HAVE OPEN CONNECTORS WITH NO TRANSITION CONNECTED
namespace Level_Generation
{
    public class LevelGenerator:MonoBehaviour
    {
        [SerializeField] private List<Room> roomsPrefabs;
        [SerializeField] private List<Transition> transitionPrefabs;

        private int _roomCount;

        private void Awake()
        {
            GenerateLevel(30);
        }

        public void GenerateLevel(int maxRooms)
        {
            _roomCount = 1;

            Room startingRoom = Instantiate(roomsPrefabs[Random.Range(0, roomsPrefabs.Count)], transform);
            startingRoom.name = "Starting Room";
            startingRoom.transform.localPosition = Vector3.zero;
            startingRoom.RandomizeOpenings(int.MaxValue);

            GenerateNeighbouringRooms(startingRoom, maxRooms);
        }

       private void GenerateNeighbouringRooms(Room room, int maxRooms)
        {
            if (_roomCount >= maxRooms) return;

            List<Connector> connectors = room.GetActiveConnectors();

            foreach (Connector connector in connectors)
            {
                if (connector.isUsed) continue;
                if (_roomCount >= maxRooms) break;

                // 1. CREATE TRANSITION
                Transition newTransition = Instantiate(
                    transitionPrefabs[Random.Range(0, transitionPrefabs.Count)], transform);

                SnapToConnector(newTransition.transform, newTransition.EntryConnector.transform, connector.transform);
                connector.isUsed = true;
                newTransition.EntryConnector.isUsed = true;

                // 2. CREATE NEW ROOM AND CONNECT THE NEW ROOM TO TRANSITION
                Room newRoom = Instantiate(
                    roomsPrefabs[Random.Range(0, roomsPrefabs.Count)], transform);

                newRoom.RandomizeOpenings(Random.Range(1, 4));

                List<Connector> newRoomConnectors = newRoom.GetActiveConnectors();
                if (newRoomConnectors.Count == 0)
                {
                    Destroy(newRoom.gameObject);
                    Destroy(newTransition.gameObject);
                    continue;
                }

                Connector entryPointOnNewRoom = newRoomConnectors[Random.Range(0, newRoomConnectors.Count)];

                SnapToConnector(newRoom.transform, entryPointOnNewRoom.transform, newTransition.ExitConnector.transform);

                newTransition.ExitConnector.isUsed = true;
                entryPointOnNewRoom.isUsed = true;

                _roomCount++;
                
                GenerateNeighbouringRooms(newRoom, maxRooms);
            }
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