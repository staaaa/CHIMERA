using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Level_Generation;
using LevelTools;
using Perks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Checks
{
    /// <summary>Checks that don't need the game to run: floor layouts and formulas.</summary>
    public static class EditChecks
    {
        private static int _failed;

        [MenuItem("Tools/CHIMERA/Check 1000 random floors")]
        public static void RunFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            RunAll();
        }

        public static void Run() => EditorApplication.Exit(RunAll() == 0 ? 0 : 1);

        private static int RunAll()
        {
            _failed = 0;
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            CheckFloors(Object.FindFirstObjectByType<LevelGenerator>(), 1000);
            CheckSpawns();
            CheckPerks();
            Debug.Log($"[CHECK] Edit checks finished, failed: {_failed}");
            return _failed;
        }

        private static void Expect(bool condition, string text)
        {
            if (condition) return;
            _failed++;
            Debug.LogError($"[CHECK] FAIL {text}");
        }

        private static void CheckFloors(LevelGenerator generator, int count)
        {
            var usedRooms = new Dictionary<string, int>();
            var usedTransitions = new Dictionary<string, int>();
            var watch = Stopwatch.StartNew();
            double slowest = 0;

            for (int i = 0; i < count; i++)
            {
                UnityEngine.Random.InitState(i);
                double start = watch.Elapsed.TotalMilliseconds;
                FloorPlan plan = generator.PlanFloor(generator.RoomsPerFloor);
                slowest = Math.Max(slowest, watch.Elapsed.TotalMilliseconds - start);

                Expect(plan != null, $"floor {i}: no layout");
                if (plan == null) continue;

                Expect(plan.Rooms.Count == generator.RoomsPerFloor + 1, $"floor {i}: {plan.Rooms.Count} rooms");
                Expect(plan.Rooms.Count(r => r.Prefab.Category == RoomCategory.PerkMachine) == 1, $"floor {i}: wrong number of perk rooms");
                Expect(plan.StartRoom.Prefab.Category == RoomCategory.Small, $"floor {i}: start room is not small");
                Expect(plan.Transitions.Count == plan.Rooms.Count - 1, $"floor {i}: {plan.Transitions.Count} corridors");
                CheckOverlaps(plan, i);
                CheckConnections(plan, i);

                foreach (PlannedRoom room in plan.Rooms) Count(usedRooms, room.Prefab.name);
                foreach (PlannedTransition transition in plan.Transitions) Count(usedTransitions, transition.Prefab.name);
            }

            Debug.Log($"[CHECK] {count} floors, average {watch.Elapsed.TotalMilliseconds / count:F1} ms, slowest {slowest:F0} ms");
            Debug.Log("[CHECK] rooms: " + string.Join(", ", usedRooms.OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value}")));
            Debug.Log("[CHECK] corridors: " + string.Join(", ", usedTransitions.OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value}")));
        }

        private static void Count(Dictionary<string, int> counts, string key)
        {
            counts.TryGetValue(key, out int value);
            counts[key] = value + 1;
        }

        // Corridors go half a meter into the wall of their rooms, nothing else may overlap
        private static void CheckOverlaps(FloorPlan plan, int floor)
        {
            var all = plan.Rooms.Select(r => (bounds: r.Bounds, item: (object)r))
                .Concat(plan.Transitions.Select(t => (bounds: t.Bounds, item: (object)t))).ToList();

            for (int a = 0; a < all.Count; a++)
            for (int b = a + 1; b < all.Count; b++)
            {
                Vector3 depth = Vector3.Min(all[a].bounds.max, all[b].bounds.max) - Vector3.Max(all[a].bounds.min, all[b].bounds.min);
                float overlap = Mathf.Min(depth.x, depth.y, depth.z);
                bool connected = all[b].item is PlannedTransition t && (all[a].item == t.From || all[a].item == t.To);
                Expect(overlap <= (connected ? 0.51f : 0.61f), $"floor {floor}: overlap of {overlap:F2} m");
            }
        }

        private static void CheckConnections(FloorPlan plan, int floor)
        {
            foreach (PlannedTransition t in plan.Transitions)
            {
                CheckJoint(t.From.GetConnectorPose(t.FromWall), t, t.Prefab.EntryConnector, floor);
                CheckJoint(t.To.GetConnectorPose(t.ToWall), t, t.Prefab.ExitConnector, floor);
            }
        }

        private static void CheckJoint(Pose room, PlannedTransition t, Connector connector, int floor)
        {
            Pose local = PlacementMath.LocalPose(t.Prefab.transform, connector.transform);
            Vector3 position = t.Position + t.Rotation * local.position;
            Vector3 forward = t.Rotation * local.rotation * Vector3.forward;
            Expect(Vector3.Distance(position, room.position) < 0.02f, $"floor {floor}: {t.Prefab.name} is not joined");
            Expect(Vector3.Dot(forward, room.rotation * Vector3.forward) < -0.99f, $"floor {floor}: {t.Prefab.name} is turned the wrong way");
        }

        private static void CheckSpawns()
        {
            UnityEngine.Random.InitState(1);
            foreach (Difficulty difficulty in Enum.GetValues(typeof(Difficulty)))
            {
                for (int floor = 1; floor <= 11; floor++)
                {
                    float arena = (difficulty == Difficulty.Easy ? 0.55f : difficulty == Difficulty.Medium ? 0.65f : 0.75f)
                                     + 0.025f * (Mathf.Min(floor, 10) - 1);
                    Expect(Mathf.Abs(SpawnCalculator.GetChance(RoomCategory.Arena, difficulty, floor) - arena) < 0.0001f, $"chance for {difficulty} {floor}");

                    foreach ((RoomCategory category, int points) in new[] { (RoomCategory.Small, 10), (RoomCategory.Medium, 30), (RoomCategory.Arena, 80) })
                    {
                        (int min, int max) = SpawnCalculator.GetLimits(category, points, difficulty, floor);
                        if (difficulty == Difficulty.Medium && floor == 1 && category != RoomCategory.Arena)
                            Expect((min, max) == (category == RoomCategory.Small ? (3, 5) : (12, 16)), $"{category} rooms on the first floor: {min}-{max}");
                        if (category == RoomCategory.Small) Expect(max <= 6, $"up to {max} enemies in a small room");
                        var counts = new List<int>();
                        for (int i = 0; i < 2000; i++)
                        {
                            List<int> selected = SpawnCalculator.SelectPoints(category, points, difficulty, floor, () => UnityEngine.Random.value);
                            counts.Add(selected.Count);
                            Expect(selected.Distinct().Count() == selected.Count, "a spawn point was used twice");
                            Expect(selected.Count >= min && selected.Count <= max, $"{selected.Count} of {points} enemies");
                        }
                        if (floor == 1 || floor == 10)
                            Debug.Log($"[CHECK] {difficulty}, floor {floor}, {category}: {counts.Min()}-{counts.Max()}, average {counts.Average():F1}");
                    }
                }
            }
        }

        private static void CheckPerks()
        {
            PerkDefinition[] perks = Resources.LoadAll<PerkDefinition>("Perks");
            Expect(perks.Length == 4, $"{perks.Length} perks");
            foreach (PerkDefinition perk in perks)
            {
                float first = perk.GetTotalBonus(1);
                Expect(Mathf.Approximately(perk.GetTotalBonus(2), first * 1.5f), $"{perk.name}: second copy");
                Expect(Mathf.Approximately(perk.GetTotalBonus(3), first * 1.75f), $"{perk.name}: third copy");
            }
        }
    }
}
