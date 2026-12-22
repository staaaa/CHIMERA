using System.Collections;
using UnityEngine;

namespace Level_Generation
{
    /// <summary>
    /// A corridor between two rooms that works as an airlock. The door to a room with enemies is closed. When the player
    /// comes in, enemies spawn, the door behind closes and then the door to the room opens. It closes again when
    /// the player gets into the room, and all doors open after the fight.
    /// </summary>
    public class Transition:MonoBehaviour
    {
        private enum Phase { Waiting, Cycling, DoorOpen, Fight }

        // The player's radius is 0.5, so a closing door never touches the player
        private const float DoorClearance = 1.1f;

        [SerializeField] private Connector entryConnector;
        [SerializeField] private Connector exitConnector;
        [SerializeField] private Door entryDoor;
        [SerializeField] private Door exitDoor;
        [Tooltip("Time between closing the door behind the player and opening the one to the room.")]
        [SerializeField] private float airlockDelay = 0.6f;

        private Phase _phase;
        private Room _entryRoom;
        private Room _exitRoom;
        private Room _targetRoom;
        private Door _targetDoor;
        private FloorManager _floor;
        private Coroutine _cycle;

        public Connector EntryConnector => entryConnector;
        public Connector ExitConnector => exitConnector;
        public Door EntryDoor => entryDoor;
        public Door ExitDoor => exitDoor;
        public Room EntryRoom => _entryRoom;
        public Room ExitRoom => _exitRoom;
        public BoxCollider Bounds => GetComponent<BoxCollider>();

        public void Connect(Room entryRoom, Room exitRoom)
        {
            _entryRoom = entryRoom;
            _exitRoom = exitRoom;
            entryConnector.isUsed = true;
            exitConnector.isUsed = true;
        }

        /// <summary>Called when the floor starts, when it is reset and after a room is cleared.</summary>
        public void ResetDoors(FloorManager floor)
        {
            _floor = floor;
            _phase = Phase.Waiting;
            _targetRoom = null;
            if (_cycle != null) StopCoroutine(_cycle);
            _cycle = null;

            entryDoor.SetOpen(_entryRoom.IsCleared);
            exitDoor.SetOpen(_exitRoom.IsCleared);
        }

        private void Update()
        {
            if (_floor == null || _floor.Player == null) return;
            Vector3 player = _floor.Player.position;

            if (_phase == Phase.Waiting)
            {
                if (_entryRoom.IsCleared != _exitRoom.IsCleared && IsInside(player))
                {
                    _phase = Phase.Cycling;
                    _cycle = StartCoroutine(CycleDoors(_entryRoom.IsCleared));
                }
            }
            else if (_phase == Phase.DoorOpen)
            {
                if (_targetDoor.DistanceOutside(player) > DoorClearance && _targetRoom.ContainsPoint(player))
                {
                    _phase = Phase.Fight;
                    _targetDoor.SetOpen(false);
                    _floor.StartFight(_targetRoom);
                }
            }
        }

        private bool IsInside(Vector3 point)
        {
            return entryDoor.DistanceOutside(point) < -DoorClearance &&
                   exitDoor.DistanceOutside(point) < -DoorClearance &&
                   LevelGeometry.ContainsPoint(Bounds, point);
        }

        private IEnumerator CycleDoors(bool towardsExit)
        {
            _targetRoom = towardsExit ? _exitRoom : _entryRoom;
            _targetDoor = towardsExit ? exitDoor : entryDoor;
            Door doorBehind = towardsExit ? entryDoor : exitDoor;

            _floor.SpawnEnemies(_targetRoom);
            doorBehind.SetOpen(false);
            yield return new WaitForSeconds(airlockDelay);
            _targetDoor.SetOpen(true);
            _phase = Phase.DoorOpen;
        }
    }
}
