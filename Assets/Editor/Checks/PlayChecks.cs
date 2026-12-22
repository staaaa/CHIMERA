using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Character.Combat;
using DialogBox;
using Enemies;
using Interaction;
using Level_Generation;
using LevelTools;
using Perks;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Checks
{
    /// <summary>
    /// Plays the main scene with a virtual keyboard and mouse and checks if everything works. Run from the command line:
    /// -executeMethod Checks.PlayChecks.Run, without -quit. An optional -checks argument picks checks by name.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayChecks
    {
        private const string RunningKey = "CHIMERA.PlayChecks";
        private const float Step = 0.02f;

        private static int _failed;
        private static bool _expectErrors;
        private static MonoBehaviour _host;
        private static Keyboard _keyboard;
        private static Mouse _mouse;
        private static CharacterController _player;
        private static Rigidbody _body;
        private static EntityStats _stats;
        private static PlayerState _state;
        private static PlayerStateMachine _machine;
        private static FloorManager _floor;
        private static float _nextRoomX = 3000f;

        static PlayChecks()
        {
            if (SessionState.GetBool(RunningKey, false)) EditorApplication.update += WaitForPlayMode;
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            SessionState.SetBool(RunningKey, true);
            EditorApplication.EnterPlaymode();
        }

        private static void WaitForPlayMode()
        {
            if (!EditorApplication.isPlaying || EventSystem.current == null || Time.frameCount < 3) return;
            EditorApplication.update -= WaitForPlayMode;
            SessionState.SetBool(RunningKey, false);

            Application.logMessageReceived += (message, trace, type) =>
            {
                if (type != LogType.Exception && type != LogType.Error || message.StartsWith("[CHECK]") || _expectErrors) return;
                _failed++;
                Debug.Log($"[CHECK] FAIL error in the log: {message} {trace.Split('\n').FirstOrDefault()}");
            };

            Time.captureDeltaTime = Step;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _keyboard = InputSystem.AddDevice<Keyboard>("Check keyboard");
            _mouse = InputSystem.AddDevice<Mouse>("Check mouse");

            _player = Object.FindFirstObjectByType<CharacterController>();
            _body = _player.GetComponent<Rigidbody>();
            _stats = _player.GetComponent<EntityStats>();
            _state = AssetDatabase.LoadAssetAtPath<PlayerState>("Assets/Scripts/Character/State/PlayerState.asset");
            _machine = _state.stateMachine;
            _floor = Object.FindFirstObjectByType<FloorManager>();
            _host = EventSystem.current;
            _host.StartCoroutine(RunAll());
        }

        private static IEnumerator RunAll()
        {
            var checks = new (string name, Func<IEnumerator> run)[]
            {
                ("start", CheckStart),
                ("ui", CheckUi),
                ("movement", CheckMovement),
                ("combat", CheckCombat),
                ("walk", CheckWalkingRooms),
                ("corridors", CheckWalkingCorridors),
                ("enemies", CheckEnemies),
                ("speed", CheckFastPlayer),
                ("arena", CheckArenas),
                ("floors", CheckFloors)
            };
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-checks");
            string[] wanted = index >= 0 ? arguments[index + 1].Split(',') : null;

            foreach ((string name, Func<IEnumerator> run) in checks)
            {
                if (wanted != null && !wanted.Contains(name)) continue;
                Debug.Log($"[CHECK] --- {name}");
                yield return Guard(run());
                Release();
                yield return null;
            }

            Debug.Log($"[CHECK] Play checks finished, failed: {_failed}");
            EditorApplication.Exit(_failed == 0 ? 0 : 1);
        }

        // An exception inside of a coroutine would stop all checks without any result
        private static IEnumerator Guard(IEnumerator routine)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(routine);
            while (stack.Count > 0)
            {
                object current;
                try
                {
                    if (!stack.Peek().MoveNext())
                    {
                        stack.Pop();
                        continue;
                    }
                    current = stack.Peek().Current;
                }
                catch (Exception e)
                {
                    Fail($"exception {e}");
                    yield break;
                }
                if (current is IEnumerator nested) stack.Push(nested);
                else yield return current;
            }
        }

        // ---------------------------------------------------------------- helpers

        private static void Fail(string text)
        {
            _failed++;
            Debug.Log($"[CHECK] FAIL {text}");
        }

        private static void Expect(bool condition, string text)
        {
            if (condition) Debug.Log($"[CHECK] ok {text}");
            else Fail(text);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static void Hold(params Key[] keys) => InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));

        private static void Release()
        {
            Hold();
            InputSystem.QueueStateEvent(_mouse, new MouseState());
        }

        private static IEnumerator Press(Key key)
        {
            Hold(key);
            yield return Frames(3);
            Hold();
            yield return Frames(3);
        }

        private static void LookAlong(Vector3 direction)
        {
            _state.rotation = new Vector2(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, 0f);
        }

        private static float HorizontalSpeed => new Vector2(_body.linearVelocity.x, _body.linearVelocity.z).magnitude;

        private static IEnumerator Place(Vector3 floorPoint)
        {
            Hold();
            _player.Teleport(floorPoint + Vector3.up * 1.1f);
            yield return Frames(15);
        }

        private static Room CreateRoom(string name)
        {
            Room prefab = LevelValidator.Prefabs<Room>().First(r => r.name.StartsWith(name));
            float half = prefab.Bounds.size.x / 2f;
            _nextRoomX += half + 50f;
            Room room = Object.Instantiate(prefab, new Vector3(_nextRoomX, 0f, 0f), Quaternion.identity);
            _nextRoomX += half;
            room.name = prefab.name;
            Physics.SyncTransforms();
            return room;
        }

        /// <summary>Holds W and steers with the camera, without jumping.</summary>
        private static IEnumerator WalkTo(Vector3 target, string text)
        {
            Vector3 corner = target;
            for (int i = 0; i < 2500; i++)
            {
                Vector3 feet = _player.transform.position + Vector3.down;
                if (IsClose(target - feet, 0.7f))
                {
                    Hold();
                    yield return Frames(5);
                    yield break;
                }

                if (i % 5 == 0) corner = GetNextCorner(feet, target);
                Vector3 difference = corner - feet;
                difference.y = 0f;
                LookAlong(difference);
                // A calm walk, full speed would throw the player off the stairs
                if (HorizontalSpeed < Mathf.Min(8f, 1f + difference.magnitude * 3f)) Hold(Key.W);
                else Hold();
                yield return null;
            }
            Hold();
            Fail($"{text}: stuck at {_player.transform.position}, corner {corner}");
        }

        private static bool IsClose(Vector3 difference, float distance)
        {
            return Mathf.Abs(difference.y) < 1.2f && new Vector2(difference.x, difference.z).magnitude < distance;
        }

        private static Vector3 GetNextCorner(Vector3 from, Vector3 target)
        {
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(from, out NavMeshHit a, 2f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(target, out NavMeshHit b, 2f, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path)) return target;

            foreach (Vector3 corner in path.corners)
            {
                if (!IsClose(corner - from, 0.2f)) return corner;
            }
            return target;
        }

        // ---------------------------------------------------------------- checks

        private static IEnumerator CheckStart()
        {
            yield return Frames(50);
            Expect(_floor.CurrentFloor == 1 && _floor.Generator.Rooms.Count == _floor.Generator.RoomsPerFloor + 1, "the first floor is built");
            Expect(_floor.Generator.StartRoom.ContainsPoint(_player.transform.position), "the player is in the start room");
            Expect(_machine.GetMovementState() == PlayerMovementState.Grounded, "the player stands on the floor");
            Expect(Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Length == 0, "no enemies at the start");
            Expect(FindText("HUD/Health/Text") == "HP 100/100", $"health text: {FindText("HUD/Health/Text")}");
        }

        private static string FindText(string path) => GameObject.Find("Canvas").transform.Find(path).GetComponent<TMP_Text>().text;

        private static IEnumerator CheckUi()
        {
            // Bug 17 and 15: one item after switching the placer off and on, before the inventory was opened
            var placer = Object.FindFirstObjectByType<ItemPlacer>();
            placer.enabled = false;
            placer.enabled = true;
            placer.enabled = false;
            placer.enabled = true;
            yield return Press(Key.Digit1);
            int items = Object.FindObjectsByType<Item>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Expect(items == 1, $"one key press gives one item, got {items}");

            // Bug 16
            DialogManager.Instance.ShowNextLine();
            var dialog = Object.FindFirstObjectByType<Dialog>();
            for (int round = 1; round <= 2; round++)
            {
                DialogManager.Instance.SetCurrentDialog(dialog);
                yield return Frames(3);
                Expect(_machine.GetState() == PlayerMovementState.InDialog, $"dialog opens, time {round}");
                // Bug 14
                yield return Press(Key.Tab);
                yield return Press(Key.Tab);
                for (int i = 0; i < 100 && _machine.IsInUIState(); i++) DialogManager.Instance.ShowNextLine();
                Expect(!_machine.IsInUIState(), "control comes back after the dialog and Tab, Tab");
            }

            yield return Press(Key.Tab);
            Expect(_machine.GetState() == PlayerMovementState.InEquipment, "Tab opens the inventory");
            yield return Press(Key.Tab);
            Expect(!_machine.IsInUIState(), "Tab closes the inventory");
        }

        private static IEnumerator CheckMovement()
        {
            Room room = CreateRoom("Room13");
            Vector3 center = room.transform.position;

            // Bug 13: a window opened while running and in the air
            yield return Place(center + new Vector3(-20f, 0f, -8f));
            LookAlong(Vector3.right);
            Hold(Key.W);
            yield return Frames(60);
            float speed = HorizontalSpeed;
            Expect(Mathf.Abs(speed - 30f) < 1f, $"run speed {speed:F1}");
            _machine.OpenWindow(PlayerMovementState.InEquipment);
            yield return Frames(60);
            Expect(HorizontalSpeed < 0.5f, $"the player stops when a window is open, speed {HorizontalSpeed:F1}");
            _machine.CloseWindow(PlayerMovementState.InEquipment);
            Hold();
            _player.Teleport(center + new Vector3(0f, 12f, -8f));
            _machine.OpenWindow(PlayerMovementState.InEquipment);
            yield return Frames(60);
            Expect(_player.transform.position.y < 1.5f, "the player falls down when a window is open");
            _machine.CloseWindow(PlayerMovementState.InEquipment);

            // Bug 12: hitting the ceiling
            Transition hall = Object.Instantiate(LevelValidator.Prefabs<Transition>().First(t => t.name.Contains("Hall")),
                center + Vector3.up * 200f, Quaternion.identity);
            Physics.SyncTransforms();
            yield return Place(hall.transform.position + new Vector3(0f, 0f, 9f));
            bool wallrun = false;
            for (int i = 0; i < 100; i++)
            {
                Hold(i % 10 < 5 ? new[] { Key.Space } : Array.Empty<Key>());
                yield return null;
                wallrun |= _machine.GetMovementState() == PlayerMovementState.Wallrunning;
            }
            Expect(!wallrun, "no wallrun on the ceiling");
            Object.Destroy(hall.gameObject);

            // Perks change the real speed and jump
            yield return Place(center + new Vector3(-20f, 0f, -8f));
            float jump = 0f;
            yield return MeasureJump(v => jump = v);
            Expect(Mathf.Abs(jump - 20f) < 2.5f, $"jump speed {jump:F1}");

            var perks = _player.GetComponent<PlayerPerks>();
            foreach (float expected in new[] { 1.5f, 1.75f })
            {
                foreach (PerkDefinition perk in Resources.LoadAll<PerkDefinition>("Perks")) perks.Add(perk);
                yield return Place(center + new Vector3(-30f, 0f, -8f));
                LookAlong(Vector3.right);
                Hold(Key.W);
                yield return Frames(57);
                Expect(Mathf.Abs(HorizontalSpeed - 30f * expected) < 1f, $"run speed with perks {HorizontalSpeed:F1}");
                yield return Place(center + new Vector3(-20f, 0f, -8f));
                float higher = 0f;
                yield return MeasureJump(v => higher = v);
                Expect(Mathf.Abs(higher - 20f * expected) < 2.5f, $"jump speed with perks {higher:F1}");
            }
            Expect(Mathf.Approximately(_stats.MeleeMultiplier, 2.5f) && Mathf.Approximately(_stats.RangedMultiplier, 2.5f), "damage multipliers after two copies");
            ResetPerks();
            Object.Destroy(room.gameObject);
        }

        private static void ResetPerks()
        {
            Object.DestroyImmediate(_player.GetComponent<PlayerPerks>());
            _player.gameObject.AddComponent<PlayerPerks>();
            _player.SpeedMultiplier = 1f;
            _player.JumpMultiplier = 1f;
            _stats.MeleeBonusMultiplier = 1f;
            _stats.RangedBonusMultiplier = 1f;
        }

        private static IEnumerator MeasureJump(Action<float> result)
        {
            float fastest = 0f;
            Hold(Key.Space);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
                fastest = Mathf.Max(fastest, _body.linearVelocity.y);
            }
            Hold();
            yield return Frames(60);
            result(fastest);
        }

        private static T Spawn<T>(Room room, Vector3 position, bool active) where T : EnemyBase
        {
            T prefab = LevelValidator.Prefabs<EnemyBase>().OfType<T>().First();
            T enemy = Object.Instantiate(prefab, position + Vector3.up * prefab.SpawnHeight, Quaternion.identity);
            enemy.Initialize(_player.transform, room);
            if (active) enemy.Activate();
            return enemy;
        }

        private static IEnumerator CheckCombat()
        {
            Room room = CreateRoom("Room02");
            Vector3 center = room.transform.position;
            yield return Place(center + new Vector3(-5f, 0f, -5f));

            // Fists: 5 damage, 10 with the perk. An enemy that is not active can't be hurt
            var dummy = Spawn<ChaserEnemy>(room, center + new Vector3(-5f, 0f, -3f), false);
            var stats = dummy.GetComponent<EntityStats>();
            LookAlong(Vector3.forward);
            yield return Frames(3);
            yield return Click();
            Expect(Mathf.Approximately(stats.Health, 15f), "a waiting enemy can't be hurt");
            stats.IsInvulnerable = false;
            yield return Frames(50);
            yield return Click();
            Expect(Mathf.Approximately(stats.Health, 10f), $"a punch takes 5 HP, left {stats.Health}");

            // Bug 7
            bool defeated = false;
            dummy.Defeated += _ => defeated = true;
            _stats.MeleeBonusMultiplier = 2f;
            yield return Frames(50);
            yield return Click();
            _stats.MeleeBonusMultiplier = 1f;
            Expect(defeated && dummy == null, "a punch with the perk takes 10 HP and the enemy dies");

            // Bug 8: a shot from outside into the room, through its trigger
            var target = Spawn<ShooterEnemy>(room, center + new Vector3(0f, 0f, -5f), false);
            var targetStats = target.GetComponent<EntityStats>();
            targetStats.IsInvulnerable = false;
            yield return Frames(3);
            var gun = new GameObject("Gun").transform;
            gun.position = center + new Vector3(0f, 1f, -20f);
            AttackResolver.ResolveRangedAttack(gun, gun, Vector3.forward, 50f, 3f, ~0);
            Expect(Mathf.Approximately(targetStats.Health, 12f), $"a shot reaches another room, left {targetStats.Health}");

            // Bug 11
            for (int i = 0; i < 200; i++)
            {
                AttackResolver.ResolveRangedAttack(gun, gun, Vector3.up, 5f, 3f, ~0);
                yield return null;
            }
            Expect(AttackResolver.debugGizmos.Count < 60, $"old gizmos are removed, left {AttackResolver.debugGizmos.Count}");
            Object.Destroy(gun.gameObject);
            Object.Destroy(target.gameObject);
            Object.Destroy(room.gameObject);
        }

        private static IEnumerator Click()
        {
            InputSystem.QueueStateEvent(_mouse, new MouseState().WithButton(MouseButton.Left));
            yield return Frames(2);
            InputSystem.QueueStateEvent(_mouse, new MouseState());
            yield return Frames(2);
        }

        private static IEnumerator CheckWalkingRooms()
        {
            foreach (Room prefab in LevelValidator.Prefabs<Room>().Where(r => r.Category != RoomCategory.PerkMachine))
            {
                int failedBefore = _failed;
                Room room = CreateRoom(prefab.name);
                foreach (Wall wall in room.Walls) wall.SetOpen(true);
                Vector3[] doors = room.Walls.Select(w => SpawnPointPlacer.GetDoorFloor(w.GetConnector())).ToArray();
                yield return Place(doors[0]);
                for (int i = 1; i <= doors.Length; i++)
                {
                    Wall wall = room.Walls[i % doors.Length];
                    yield return WalkTo(doors[i % doors.Length], $"{room.name}, way to {wall.name}");
                    // Also into the doorway
                    Transform connector = wall.GetConnector().transform;
                    yield return WalkTo(connector.position + Vector3.down * 1.5f, $"{room.name}, into {wall.name}");
                }
                if (_failed == failedBefore) Debug.Log($"[CHECK] ok {room.name}: walked to {doors.Length} doors");
                Object.Destroy(room.gameObject);
                yield return null;
            }
        }

        private static IEnumerator CheckWalkingCorridors()
        {
            foreach (Transition prefab in LevelValidator.Prefabs<Transition>())
            {
                int failedBefore = _failed;
                _nextRoomX += 100f;
                Transition corridor = Object.Instantiate(prefab, new Vector3(_nextRoomX, 0f, 0f), Quaternion.identity);
                corridor.EntryDoor.SetOpen(true);
                corridor.ExitDoor.SetOpen(true);
                Physics.SyncTransforms();
                var surface = corridor.gameObject.AddComponent<NavMeshSurface>();
                surface.collectObjects = CollectObjects.Children;
                surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                surface.BuildNavMesh();

                Vector3 entry = corridor.EntryDoor.transform.position - corridor.EntryDoor.transform.forward * 0.6f + Vector3.down * 1.5f;
                Vector3 exit = corridor.ExitDoor.transform.position - corridor.ExitDoor.transform.forward * 0.6f + Vector3.down * 1.5f;
                yield return Place(entry);
                yield return WalkTo(exit, $"{prefab.name}, to the exit");
                yield return WalkTo(entry, $"{prefab.name}, back to the entry");
                if (_failed == failedBefore) Debug.Log($"[CHECK] ok {prefab.name}: walked both ways");
                Object.Destroy(corridor.gameObject);
                yield return null;
            }
        }

        private static IEnumerator CheckEnemies()
        {
            Room room = CreateRoom("Room12");
            Vector3 center = room.transform.position;
            Vector3 playerSpot = center + new Vector3(0f, 0f, -16f);
            Vector3 enemySpot = center + new Vector3(0f, 0f, 16f);

            foreach (EnemyBase prefab in LevelValidator.Prefabs<EnemyBase>())
            {
                yield return Place(playerSpot);
                _stats.ResetHealth();
                Vector3 start = enemySpot + Vector3.up * (prefab.IsFlying ? 4f : prefab.SpawnHeight);
                EnemyBase enemy = Object.Instantiate(prefab, start, Quaternion.identity, room.transform);
                enemy.Initialize(_player.transform, room);
                yield return Frames(50);
                Expect(Vector3.Distance(enemy.transform.position, start) < 0.3f, $"{prefab.name} waits for the fight");
                enemy.Activate();

                float time = 0f;
                while (_stats.Health >= 100f && time < 20f)
                {
                    time += Step;
                    yield return null;
                }
                bool explodes = enemy is ExploderEnemy;
                float damage = 100f - _stats.Health;
                Expect(Mathf.Approximately(damage, explodes ? 20f : 5f), $"{prefab.name} hits for {damage} after {time:F1} s");
                yield return Frames(3);
                if (explodes) Expect(enemy == null, "the exploder is gone");

                // Attack rate
                if (!explodes)
                {
                    _stats.ResetHealth();
                    yield return Frames(300);
                    float perSecond = (100f - _stats.Health) / 6f;
                    Debug.Log($"[CHECK] {prefab.name}: {perSecond:F1} damage per second to a standing player");
                    Object.Destroy(enemy.gameObject);
                }
                foreach (Projectile projectile in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Object.Destroy(projectile.gameObject);
                yield return null;
            }

            // Killed before the explosion
            _stats.ResetHealth();
            yield return Place(playerSpot);
            var exploder = Spawn<ExploderEnemy>(room, playerSpot + Vector3.right * 2.5f, true);
            yield return Frames(15);
            exploder.GetComponent<EntityStats>().TakeDamage(100f, TypeOfDamage.MELEE);
            yield return Frames(60);
            Expect(Mathf.Approximately(_stats.Health, 100f), "an exploder killed in time does no harm");

            // A running player dodges projectiles
            var shooter = Spawn<ShooterEnemy>(room, center + new Vector3(0f, 0f, 2f), true);
            shooter.GetComponent<EntityStats>().IsInvulnerable = true;
            for (int i = 0; i < 400; i++)
            {
                LookAlong(i / 40 % 2 == 0 ? Vector3.right : Vector3.left);
                Hold(Key.W);
                yield return null;
            }
            Debug.Log($"[CHECK] a running player lost {100f - _stats.Health} HP in 8 s to one shooter");
            Hold();
            Object.Destroy(shooter.gameObject);
            _stats.ResetHealth();
            Object.Destroy(room.gameObject);
        }

        // Suspicion from the review: a fast player goes through walls
        private static IEnumerator CheckFastPlayer()
        {
            Room room = CreateRoom("Room13");
            foreach (Wall wall in room.Walls) wall.SetOpen(false);
            Transition corridor = Object.Instantiate(LevelValidator.Prefabs<Transition>().First(t => t.name == "Transition01"),
                room.transform.position + Vector3.up * 100f, Quaternion.identity);
            corridor.EntryDoor.SetOpen(false);
            corridor.ExitDoor.SetOpen(false);
            Physics.SyncTransforms();
            Random.InitState(5);

            foreach (float multiplier in new[] { 1f, 1.5f, 2f, 3f })
            {
                _player.SpeedMultiplier = multiplier;
                int escaped = 0;
                for (int i = 0; i < 60; i++)
                {
                    yield return Place(room.transform.position + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-12f, -5f)));
                    LookAlong(Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward);
                    Hold(Key.W);
                    yield return Frames(110);
                    if (!room.ContainsPoint(_player.transform.position)) escaped++;
                }
                Expect(escaped == 0, $"speed x{multiplier}: went through a wall {escaped} times of 60");

                escaped = 0;
                for (int i = 0; i < 40; i++)
                {
                    yield return Place(corridor.transform.position + new Vector3(0f, 0.5f, Random.Range(-3.5f, 0f)));
                    LookAlong(Vector3.forward);
                    Hold(Key.W);
                    yield return Frames(40);
                    if (!LevelGeometry.ContainsPoint(corridor.Bounds, _player.transform.position)) escaped++;
                }
                Expect(escaped == 0, $"speed x{multiplier}: went through a closed door {escaped} times of 40");
            }
            _player.SpeedMultiplier = 1f;
            Hold();
            Object.Destroy(corridor.gameObject);
            Object.Destroy(room.gameObject);
        }

        private static IEnumerator CheckArenas()
        {
            var table = AssetDatabase.LoadAssetAtPath<EnemyTable>("Assets/PREFABS/Enemies/EnemyTable.asset");
            foreach (Room prefab in LevelValidator.Prefabs<Room>().Where(r => r.Category == RoomCategory.Arena))
            {
                Room room = CreateRoom(prefab.name);
                foreach (Wall wall in room.Walls) wall.SetOpen(false);
                Physics.SyncTransforms();
                Vector3 spot = SpawnPointPlacer.GetDoorFloor(room.Walls[0].GetConnector());
                yield return Place(spot);

                room.Encounter.Prepare(false);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                room.Encounter.Spawn(table, Difficulty.Hard, 10, _player.transform);
                double spawnTime = watch.Elapsed.TotalMilliseconds;
                int count = room.Encounter.AliveCount;
                var starts = room.Encounter.Alive.ToDictionary(e => e, e => e.transform.position);
                string mix = string.Join(", ", room.Encounter.Alive.GroupBy(e => e.name.Replace("(Clone)", "")).Select(g => $"{g.Key} {g.Count()}"));
                room.Encounter.StartFight();
                _stats.IsInvulnerable = true;

                yield return Frames(20);
                watch.Restart();
                double worst = 0;
                const int frames = 500;
                for (int i = 0; i < frames; i++)
                {
                    double before = watch.Elapsed.TotalMilliseconds;
                    yield return null;
                    worst = Math.Max(worst, watch.Elapsed.TotalMilliseconds - before);
                }
                double average = watch.Elapsed.TotalMilliseconds / frames;

                List<EnemyBase> alive = room.Encounter.Alive.ToList();
                int outside = alive.Count(e => !room.ContainsPoint(e.transform.position));
                int idle = alive.Count(e => !(e is ShooterEnemy) && Vector3.Distance(starts[e], e.transform.position) < 1f &&
                                            Vector3.Distance(e.transform.position, spot) > 8f);
                Debug.Log($"[CHECK] {room.name}: {count} enemies ({mix}), spawning {spawnTime:F0} ms, frame {average:F1} ms, worst {worst:F0} ms");
                Expect(outside == 0, $"{room.name}: {outside} enemies outside");
                Expect(idle == 0, $"{room.name}: {idle} enemies stuck where they appeared");
                Expect(average < 8, $"{room.name}: average frame below 8 ms");

                foreach (EnemyBase enemy in alive) enemy.GetComponent<EntityStats>().Kill();
                yield return null;
                Expect(room.IsCleared, $"{room.name}: cleared after the last kill");
                _stats.IsInvulnerable = false;
                Object.Destroy(room.gameObject);
                yield return null;
            }
        }

        // ---------------------------------------------------------------- whole floors

        private static IEnumerator CheckFloors()
        {
            foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard })
            {
                var serialized = new SerializedObject(_floor);
                serialized.FindProperty("difficulty").enumValueIndex = (int)difficulty;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                yield return CheckDeath();
                yield return ClearFloor(difficulty);
                yield return CheckMachineAndExit();
            }
        }

        private static IEnumerator EnterCorridor(Transition transition, bool towardsExit)
        {
            Door near = towardsExit ? transition.EntryDoor : transition.ExitDoor;
            Expect(near.IsOpen, $"{transition.name}: the door from a cleared room is open");
            yield return Place(near.transform.position - near.transform.forward * 1.4f + Vector3.down * 1.4f);
        }

        private static IEnumerator EnterRoom(Door door)
        {
            yield return Place(door.transform.position + door.transform.forward * 1.6f + Vector3.down * 1.4f);
        }

        private static IEnumerator CheckDeath()
        {
            Transition transition = _floor.Generator.Transitions.First(t => t.EntryRoom == _floor.Generator.StartRoom);
            List<Room> rooms = _floor.Generator.Rooms.ToList();
            int floor = _floor.CurrentFloor;
            var perks = _player.GetComponent<PlayerPerks>();
            PerkDefinition perk = Resources.LoadAll<PerkDefinition>("Perks").First(p => p.Effect == PerkEffect.RangedDamage);
            perks.Add(perk);
            int copies = perks.GetCopies(perk);

            yield return EnterCorridor(transition, true);
            yield return Frames(40);
            if (transition.ExitRoom.Category != RoomCategory.PerkMachine)
            {
                yield return EnterRoom(transition.ExitDoor);
                Expect(transition.ExitRoom.Encounter.State == EncounterState.Fight, "a fight is on before the death");
            }
            _stats.TakeDamage(1000f, TypeOfDamage.MELEE);
            Expect(_stats.IsDead, "the player died");
            yield return Frames(20);
            Expect(_floor.Generator.StartRoom.ContainsPoint(_player.transform.position), "after death the player is in the start room");
            Expect(Mathf.Approximately(_stats.Health, _stats.MaxHealth) && !_stats.IsDead, "full health after death");
            Expect(_floor.CurrentFloor == floor && rooms.SequenceEqual(_floor.Generator.Rooms), "the same layout after death");
            Expect(perks.GetCopies(perk) == copies, "perks stay after death");
            Expect(Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Length == 0, "enemies are gone after death");
            Expect(_floor.Generator.Rooms.All(r => r.IsCleared == (r == _floor.Generator.StartRoom || r.Category == RoomCategory.PerkMachine)),
                "all rooms start again after death");
        }

        private static IEnumerator ClearFloor(Difficulty difficulty)
        {
            LevelGenerator generator = _floor.Generator;
            while (generator.Rooms.Any(r => !r.IsCleared))
            {
                Transition transition = generator.Transitions.First(t => t.EntryRoom.IsCleared != t.ExitRoom.IsCleared);
                bool towardsExit = transition.EntryRoom.IsCleared;
                Room room = towardsExit ? transition.ExitRoom : transition.EntryRoom;
                Door roomDoor = towardsExit ? transition.ExitDoor : transition.EntryDoor;
                Door doorBehind = towardsExit ? transition.EntryDoor : transition.ExitDoor;
                int failedBefore = _failed;
                float health = _stats.Health;

                if (roomDoor.IsOpen) Fail($"{room.name}: the door is open before entering the corridor");
                yield return EnterCorridor(transition, towardsExit);
                int points = room.GetComponentsInChildren<SpawnPoint>().Length;
                int count = room.Encounter.AliveCount;
                if (count < SpawnCalculator.GetMinimum(points)) Fail($"{room.name}: only {count} enemies");
                if (doorBehind.IsOpen) Fail($"{room.name}: the door behind is open in the airlock");
                yield return Frames(40);
                if (!roomDoor.IsOpen) Fail($"{room.name}: the door did not open");
                if (room.Encounter.Alive.Any(e => e.IsActive)) Fail($"{room.name}: enemies are active too early");

                yield return EnterRoom(roomDoor);
                if (roomDoor.IsOpen) Fail($"{room.name}: the door did not close behind the player");
                if (!room.Encounter.Alive.All(e => e.IsActive)) Fail($"{room.name}: enemies are not active");
                if (_floor.ActiveEncounter != room.Encounter) Fail("wrong active encounter");
                if (FindText("HUD/Enemies/Text") != $"Enemies: {room.Encounter.AliveCount}") Fail($"counter: {FindText("HUD/Enemies/Text")}");

                foreach (EnemyBase enemy in room.Encounter.Alive.ToList()) enemy.GetComponent<EntityStats>().Kill();
                yield return Frames(2);
                if (!room.IsCleared || !roomDoor.IsOpen || !doorBehind.IsOpen) Fail($"{room.name}: doors did not open after the fight");
                if (_stats.Health > health) Fail("the player was healed");
                if (_failed == failedBefore) Debug.Log($"[CHECK] ok floor {_floor.CurrentFloor} {difficulty}, {room.name}: {count} of {points} enemies");
                _stats.ResetHealth();
            }
            Expect(generator.Transitions.All(t => t.EntryDoor.IsOpen && t.ExitDoor.IsOpen), "all doors are open on a cleared floor");
        }

        private static IEnumerator CheckMachineAndExit()
        {
            Room perkRoom = _floor.Generator.Rooms.Single(r => r.Category == RoomCategory.PerkMachine);
            var machine = perkRoom.GetComponentInChildren<PerkMachine>();
            var interactor = _player.GetComponent<PlayerInteractor>();
            var perks = _player.GetComponent<PlayerPerks>();
            int floor = _floor.CurrentFloor;

            yield return Place(machine.transform.position + machine.transform.forward * 2.5f);
            LookAlong(-machine.transform.forward);
            yield return Frames(5);
            Expect(ReferenceEquals(interactor.Current, machine), "the machine can be used");

            yield return Press(Key.E);
            Expect(PerkWindow.Instance.IsOpen && Time.timeScale == 0f && _machine.IsInUIState(), "E opens the window and pauses the game");
            List<PerkDefinition> offer = machine.Offer.ToList();
            Expect(offer.Distinct().Count() == 3, "three different perks");
            PerkWindow.Instance.CloseButton.onClick.Invoke();
            yield return Frames(3);
            Expect(!PerkWindow.Instance.IsOpen && Time.timeScale == 1f && !_machine.IsInUIState(), "the window closes without a choice");

            yield return Press(Key.E);
            Expect(offer.SequenceEqual(machine.Offer), "the same perks after opening again");
            int before = perks.GetCopies(offer[1]);
            PerkWindow.Instance.PerkButtons[1].onClick.Invoke();
            yield return Frames(3);
            Expect(perks.GetCopies(offer[1]) == before + 1 && Time.timeScale == 1f, $"took {offer[1].DisplayName}");
            Expect(interactor.Current == null, "the machine works once");

            // Walk into the exit
            Transform exit = perkRoom.GetComponentInChildren<FloorExit>().transform;
            _stats.TakeDamage(30f, TypeOfDamage.MELEE);
            yield return Place(exit.position - perkRoom.transform.forward * 3f + Vector3.down * 1.4f);
            LookAlong(perkRoom.transform.forward);
            Hold(Key.W);
            yield return Frames(30);
            Hold();
            yield return Frames(20);
            Expect(_floor.CurrentFloor == floor + 1, $"the exit leads to floor {_floor.CurrentFloor}");
            Expect(_floor.Generator.StartRoom.ContainsPoint(_player.transform.position), "the player is in the new start room");
            Expect(Mathf.Approximately(_stats.Health, 70f), $"no healing between floors, {_stats.Health} HP");
            _stats.ResetHealth();
            ResetPerks();
        }
    }
}
