using System.Collections.Generic;
using UnityEngine;

namespace Level_Generation
{
    public class LevelGenerator:MonoBehaviour
    {
        [SerializeField] private List<Room> roomsPrefabs;
        [SerializeField] private List<Transition> transitionPrefabs;
        [Tooltip("The room with the perk machine. There is always one, at the end of the floor.")]
        [SerializeField] private Room perkRoomPrefab;

        [Tooltip("Number of rooms on a floor, together with the starting room, without the perk machine room.")]
        [SerializeField, Min(1)] private int roomsPerFloor = 8;
        [Tooltip("How many random corridor and room pairs are tried at one door before giving up on it.")]
        [SerializeField, Min(1)] private int placementAttempts = 40;

        private const int MaxLayoutAttempts = 100;

        private GameObject _floorRoot;

        public int RoomsPerFloor => roomsPerFloor;
        public Room StartRoom { get; private set; }
        public List<Room> Rooms { get; } = new List<Room>();
        public List<Transition> Transitions { get; } = new List<Transition>();

        /// <summary>Removes the current floor and builds a new one.</summary>
        public bool GenerateLevel() => GenerateLevel(roomsPerFloor);

        public bool GenerateLevel(int maxRooms)
        {
            FloorPlan plan = PlanFloor(maxRooms);
            if (plan == null)
            {
                Debug.LogError($"Level generator could not fit {maxRooms} rooms in {MaxLayoutAttempts} attempts.", this);
                return false;
            }

            Clear();
            Build(plan);
            return true;
        }

        public FloorPlan PlanFloor(int maxRooms)
        {
            var planner = new FloorPlanner(roomsPrefabs, transitionPrefabs, perkRoomPrefab, placementAttempts);
            for (int i = 0; i < MaxLayoutAttempts; i++)
            {
                FloorPlan plan = planner.TryPlan(maxRooms, transform.position);
                if (plan != null) return plan;
            }
            return null;
        }

        private void Clear()
        {
            Rooms.Clear();
            Transitions.Clear();
            StartRoom = null;
            if (_floorRoot == null) return;

            // Destroy waits until the end of the frame, the old floor must disappear now
            _floorRoot.SetActive(false);
            Destroy(_floorRoot);
        }

        private void Build(FloorPlan plan)
        {
            _floorRoot = new GameObject("Floor");
            _floorRoot.transform.SetParent(transform, false);
            Transform parent = _floorRoot.transform;

            var built = new Dictionary<PlannedRoom, Room>();
            foreach (PlannedRoom planned in plan.Rooms)
            {
                Room room = Instantiate(planned.Prefab, planned.Position, planned.Rotation, parent);
                room.name = planned.Prefab.name;
                for (int i = 0; i < planned.Used.Length; i++)
                {
                    room.Walls[i].GetConnector().isUsed = planned.Used[i];
                }
                room.OpenOnlyUsedWalls();

                built.Add(planned, room);
                Rooms.Add(room);
            }

            StartRoom = built[plan.StartRoom];
            StartRoom.name = "Starting Room";

            foreach (PlannedTransition planned in plan.Transitions)
            {
                Transition transition = Instantiate(planned.Prefab, planned.Position, planned.Rotation, parent);
                transition.name = planned.Prefab.name;
                transition.Connect(built[planned.From], built[planned.To]);
                Transitions.Add(transition);
            }

            Physics.SyncTransforms();
        }
    }
}
