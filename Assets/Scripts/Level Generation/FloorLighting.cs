using System.Collections.Generic;
using UnityEngine;

namespace Level_Generation
{
    /// <summary>
    /// Keeps the light of every room and corridor inside of it. Shadows are only where the player is and right next to it.
    /// </summary>
    [RequireComponent(typeof(FloorManager))]
    public class FloorLighting : MonoBehaviour
    {
        private readonly List<AreaLights> _areas = new List<AreaLights>();
        private FloorManager _floor;
        private Component _current;

        private void Awake()
        {
            _floor = GetComponent<FloorManager>();
            _floor.FloorStarted += OnFloorStarted;
        }

        private void OnDestroy() => _floor.FloorStarted -= OnFloorStarted;

        private void Update()
        {
            if (_floor.Player == null) return;
            Component area = FindArea(_floor.Player.position);
            // Between areas, for example in a doorway, nothing changes
            if (area == null || area == _current) return;
            _current = area;
            RefreshShadows();
        }

        private void OnFloorStarted(int floor)
        {
            _areas.Clear();
            _current = null;

            var layers = new Dictionary<Room, uint>();
            foreach (Room room in _floor.Generator.Rooms) layers[room] = Separate(room);
            foreach (Transition transition in _floor.Generator.Transitions)
            {
                uint layer = Separate(transition);
                // Doors are visible from both sides
                AddLayer(transition.EntryDoor, layer | layers[transition.EntryRoom]);
                AddLayer(transition.ExitDoor, layer | layers[transition.ExitRoom]);
            }
        }

        private uint Separate(Component area)
        {
            var lights = area.GetComponent<AreaLights>();
            if (lights == null) lights = area.gameObject.AddComponent<AreaLights>();
            lights.SetShadows(false);
            _areas.Add(lights);
            return lights.Separate(_areas.Count - 1);
        }

        private static void AddLayer(Door door, uint mask)
        {
            foreach (Renderer part in door.GetComponentsInChildren<Renderer>(true)) part.renderingLayerMask = mask;
        }

        private Component FindArea(Vector3 point)
        {
            foreach (Transition transition in _floor.Generator.Transitions)
                if (LevelGeometry.ContainsPoint(transition.Bounds, point)) return transition;
            foreach (Room room in _floor.Generator.Rooms)
                if (room.ContainsPoint(point)) return room;
            return null;
        }

        private void RefreshShadows()
        {
            var near = new HashSet<Component> { _current };
            foreach (Transition transition in _floor.Generator.Transitions)
            {
                if (transition == _current)
                {
                    near.Add(transition.EntryRoom);
                    near.Add(transition.ExitRoom);
                }
                else if (transition.EntryRoom == _current || transition.ExitRoom == _current) near.Add(transition);
            }

            foreach (AreaLights lights in _areas)
            {
                lights.SetShadows(near.Contains(lights.GetComponent<Room>()) || near.Contains(lights.GetComponent<Transition>()));
            }
        }
    }
}
