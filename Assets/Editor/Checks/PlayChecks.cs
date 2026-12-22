using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Character.Combat;
using DialogBox;
using Enemies;
using Equipment;
using Equipment.GearInventory;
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
using UnityEngine.SceneManagement;
using UnityEngine.UI;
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
        private const float RunSpeed = 15f;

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
                ("wallrun", CheckWallrun),
                ("items", CheckItems),
                ("combat", CheckCombat),
                ("walk", CheckWalkingRooms),
                ("corridors", CheckWalkingCorridors),
                ("enemies", CheckEnemies),
                ("speed", CheckFastPlayer),
                ("squad", CheckSquad),
                ("arena", CheckArenas),
                ("light", CheckLight),
                ("floors", CheckFloors),
                // Leaves the game scene, so it has to be the last one
                ("menu", CheckMenu)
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
            int items = Object.FindObjectsByType<Item>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(i => i.GetComponent<WorldItem>() == null);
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
            Expect(Mathf.Abs(speed - RunSpeed) < 1f, $"run speed {speed:F1}");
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
                Expect(Mathf.Abs(HorizontalSpeed - RunSpeed * expected) < 1f, $"run speed with perks {HorizontalSpeed:F1}");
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

        private static GameObject Box(string tag, Vector3 center, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.tag = tag;
            box.transform.position = center;
            box.transform.localScale = size;
            return box;
        }

        private static bool IsWallrunning => _machine.GetMovementState() == PlayerMovementState.Wallrunning;

        /// <summary>Runs with W held and jumps after some time. The wall is on the right, 0 degrees is along it.</summary>
        private static IEnumerator JumpAtWall(Vector3 start, float angle, int runFrames)
        {
            yield return Place(start);
            LookAlong(Quaternion.Euler(0f, angle, 0f) * Vector3.forward);
            Hold(Key.W);
            yield return Frames(runFrames);
            Hold(Key.W, Key.Space);
            yield return Frames(3);
            Hold(Key.W);
        }

        private static IEnumerator CheckWallrun()
        {
            // Walls of a few parts, like in rooms with doors
            var origin = new Vector3(0f, 0f, -3000f);
            var level = new List<GameObject> { Box("Floor", origin + Vector3.down * 0.5f, new Vector3(60f, 1f, 400f)) };
            for (int i = -10; i < 10; i++)
            {
                level.Add(Box("Wall", origin + new Vector3(7.5f, 15f, i * 20f + 10f), new Vector3(1f, 30f, 20f)));
                level.Add(Box("Wall", origin + new Vector3(-7.5f, 15f, i * 20f + 10f), new Vector3(1f, 30f, 20f)));
            }
            Physics.SyncTransforms();

            foreach (float angle in new[] { 90f, 75f, 65f })
            {
                yield return JumpAtWall(origin, angle, 12);
                bool wallrun = false;
                int frames = 0;
                for (; frames < 100 && _machine.GetMovementState() != PlayerMovementState.Grounded; frames++)
                {
                    wallrun |= IsWallrunning;
                    yield return null;
                }
                Expect(!wallrun && frames < 30, $"a jump into the wall at {angle} degrees falls down after {frames * Step:F2} s");
            }

            // On the ground, pushing into the wall
            yield return Place(origin + new Vector3(4f, 0f, -100f));
            LookAlong(Quaternion.Euler(0f, 30f, 0f) * Vector3.forward);
            Hold(Key.W);
            bool grounded = true;
            float slowest = float.PositiveInfinity;
            for (int i = 0; i < 150; i++)
            {
                yield return null;
                grounded &= _machine.GetMovementState() == PlayerMovementState.Grounded;
                if (i > 100) slowest = Mathf.Min(slowest, HorizontalSpeed);
            }
            Expect(grounded && slowest > RunSpeed * 0.65f, $"walking along the wall keeps the player on the ground, speed {slowest:F1}");

            // A full wallrun
            Vector3 runStart = origin + new Vector3(2.5f, 0f, -150f);
            yield return JumpAtWall(runStart, 25f, 33);
            for (int i = 0; i < 40 && !IsWallrunning; i++) yield return null;
            Expect(IsWallrunning, "a jump along the wall starts a wallrun");
            Vector3 from = _player.transform.position;
            float highest = from.y;
            int time = 0;
            slowest = float.PositiveInfinity;
            for (; time < 200 && IsWallrunning; time++)
            {
                highest = Mathf.Max(highest, _player.transform.position.y);
                slowest = Mathf.Min(slowest, HorizontalSpeed);
                yield return null;
            }
            Expect(time * Step > 0.8f && time * Step < 1.6f && slowest > RunSpeed * 0.65f,
                $"wallrun: {time * Step:F2} s, {_player.transform.position.z - from.z:F0} m, slowest {slowest:F1} m/s, height {from.y:F1} -> {highest:F1} -> {_player.transform.position.y:F1}");
            bool again = false;
            for (int i = 0; i < 100 && _machine.GetMovementState() != PlayerMovementState.Grounded; i++)
            {
                again |= IsWallrunning;
                yield return null;
            }
            Expect(!again, "the same wall can't be used again in the air");

            // Letting W go
            yield return JumpAtWall(runStart, 25f, 33);
            for (int i = 0; i < 40 && !IsWallrunning; i++) yield return null;
            yield return Frames(10);
            bool before = IsWallrunning;
            Hold();
            yield return Frames(3);
            Expect(before && !IsWallrunning, "letting W go ends the wallrun");

            // From wall to wall
            yield return JumpAtWall(runStart, 25f, 33);
            for (int i = 0; i < 40 && !IsWallrunning; i++) yield return null;
            yield return Frames(10);
            float along = _body.linearVelocity.z;
            Hold(Key.W, Key.Space);
            yield return Frames(3);
            Hold(Key.W);
            Vector3 jump = _body.linearVelocity;
            Expect(jump.x < -10f && jump.y > 15f && jump.z > along - 2f, $"jump off the wall: speed along it {along:F1} -> {jump.z:F1}, away {-jump.x:F1}");
            // The walls are 14 m apart, that takes the second jump too
            LookAlong(Quaternion.Euler(0f, -25f, 0f) * Vector3.forward);
            yield return Frames(20);
            Hold(Key.W, Key.Space);
            for (int i = 0; i < 100 && !IsWallrunning; i++) yield return null;
            Expect(IsWallrunning && _player.transform.position.x < origin.x, "the opposite wall starts another wallrun");

            Hold();
            foreach (GameObject box in level) Object.Destroy(box);
        }

        private static Item[] AllItems() => Object.FindObjectsByType<Item>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        private static IEnumerator LookAtItem(WorldItem item, Vector3 offset)
        {
            _player.Teleport(item.transform.position + offset + Vector3.up);
            yield return Frames(15);
            Vector3 direction = item.Center - Camera.main.transform.position;
            float up = Mathf.Asin(direction.normalized.y) * Mathf.Rad2Deg;
            _state.rotation = new Vector2(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, up);
            yield return Frames(4);
        }

        private static Vector2 ScreenCenter(RectTransform rect) => RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));

        private static IEnumerator Drag(Vector2 from, Vector2 to)
        {
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = from });
            yield return Frames(3);
            for (int i = 0; i <= 10; i++)
            {
                InputSystem.QueueStateEvent(_mouse, new MouseState { position = Vector2.Lerp(from, to, i / 10f) }.WithButton(MouseButton.Left));
                yield return Frames(2);
            }
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = to });
            yield return Frames(3);
        }

        private static ItemView FindView(Item item) => Object.FindObjectsByType<ItemView>(FindObjectsSortMode.None).Single(v => v.GetItemRef() == item);

        private static IEnumerator DropWithQ(Item item)
        {
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = ScreenCenter(FindView(item).GetRectTransform()) });
            yield return Frames(3);
            yield return Press(Key.Q);
        }

        private static IEnumerator CheckItems()
        {
            _floor.ResetFloor();
            yield return Frames(30);
            // Deleted this way they still take their cells in the inventory
            List<Item> leftovers = AllItems().Where(i => i.GetComponent<WorldItem>() == null).ToList();
            foreach (Item old in leftovers) Object.DestroyImmediate(old.gameObject);
            var held = _player.GetComponent<HeldItemView>();
            EquipmentManager equipment = EquipmentManager.Instance;

            WorldItem rifle = Object.FindObjectsByType<WorldItem>(FindObjectsSortMode.None).Single();
            float distance = Vector3.Distance(rifle.transform.position, _player.transform.position);
            Expect(_floor.Generator.StartRoom.ContainsPoint(rifle.transform.position) && distance < 4f, $"the rifle lies {distance:F1} m from the player");
            Expect(Physics.Raycast(rifle.transform.position, Vector3.down, 0.3f), "the rifle lies on the ground");

            yield return LookAtItem(rifle, Vector3.back * 2f);
            var interactor = _player.GetComponent<PlayerInteractor>();
            Expect(ReferenceEquals(interactor.Current, rifle), $"the rifle can be picked up: {interactor.Current?.Prompt}");
            yield return Press(Key.E);
            Item item = rifle.Item;
            Expect(!rifle.gameObject.activeSelf && interactor.Current == null, "E takes the rifle");

            Sprite icon = item.GetSprite();
            Color[] pixels = icon.texture.GetPixels();
            float filled = pixels.Count(p => p.a > 0.9f) / (float)pixels.Length;
            Expect(icon.texture.width == icon.texture.height * 2 && filled > 0.2f && filled < 0.8f && pixels[0].a < 0.01f, $"icon {icon.texture.width}x{icon.texture.height}, filled {filled:P0}");

            // From the inventory to the right hand with the mouse
            yield return Press(Key.Tab);
            ItemView view = FindView(item);
            Expect(item.GetDimensions() == (2, 1) && view.GetRectTransform().rect.size == new Vector2(192f, 96f), "the rifle takes 2x1 in the inventory");
            var gear = Object.FindFirstObjectByType<GearLayer>();
            RectTransform slot = null;
            var slots = new SerializedObject(gear).FindProperty("itemSlots");
            for (int i = 0; i < slots.arraySize; i++)
            {
                SerializedProperty entry = slots.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("gearType").intValue == (int)GearType.RIGHTHAND) slot = (RectTransform)entry.FindPropertyRelative("slotTransform").objectReferenceValue;
            }
            yield return Drag(ScreenCenter(view.GetRectTransform()), ScreenCenter(slot));
            Expect(equipment.GetItemInGearSlot(GearType.RIGHTHAND, out Item inHand) && inHand == item, "the rifle dragged to the right hand");
            Expect(held.GetModel(GearType.RIGHTHAND) != null && held.GetModel(GearType.LEFTHAND) == null, "the rifle is visible in the right hand");
            yield return SavePicture("equipment");
            yield return Press(Key.Tab);

            // Shooting
            Room room = CreateRoom("Room13");
            yield return Place(room.transform.position + new Vector3(0f, 0f, -20f));
            var dummy = Spawn<ChaserEnemy>(room, room.transform.position + new Vector3(0f, 0f, -8f), false);
            var dummyStats = dummy.GetComponent<EntityStats>();
            dummyStats.IsInvulnerable = false;
            int hits = 0;
            dummyStats.HealthChanged += (_, _) => hits++;
            LookAlong(dummy.transform.position - _player.transform.position);
            yield return Frames(3);
            InputSystem.QueueStateEvent(_mouse, new MouseState().WithButton(MouseButton.Right));
            yield return Frames(2);
            yield return SavePicture("shot");
            yield return Frames(30);
            InputSystem.QueueStateEvent(_mouse, new MouseState());
            yield return Frames(3);
            Expect(dummy == null && hits == 3, $"a chaser dies after {hits} hits");

            // Dropping from the hand and taking back
            yield return Place(room.transform.position + new Vector3(0f, 0f, -20f));
            yield return Press(Key.Tab);
            yield return DropWithQ(item);
            yield return Press(Key.Tab);
            yield return Frames(30);
            Expect(rifle.gameObject.activeSelf && !equipment.GetItemInGearSlot(GearType.RIGHTHAND, out _) && held.GetModel(GearType.RIGHTHAND) == null, "Q drops the rifle from the hand");
            float height = rifle.transform.position.y - room.transform.position.y;
            Expect(height > 0f && height < 0.2f && rifle.transform.parent == room.transform, $"the dropped rifle lies on the ground, {height:F2} m");
            yield return SavePicture("ground");
            yield return LookAtItem(rifle, Vector3.back * 2f);
            yield return Press(Key.E);
            Expect(!rifle.gameObject.activeSelf, "the dropped rifle can be taken again");

            // An item without a model
            yield return Press(Key.Digit1);
            Item duck = AllItems().Single(i => i != item);
            yield return Press(Key.Q);
            Expect(!duck.gameObject.activeSelf, "Q does nothing when the inventory is closed");
            yield return Press(Key.Tab);
            yield return DropWithQ(duck);
            yield return Press(Key.Tab);
            yield return Frames(30);
            var duckInWorld = duck.GetComponent<WorldItem>();
            Expect(duck.gameObject.activeSelf && duckInWorld != null, "a duck can be dropped");
            yield return LookAtItem(duckInWorld, Vector3.back * 2f);
            yield return SavePicture("duck");
            Expect(ReferenceEquals(interactor.Current, duckInWorld), "a duck can be picked up");

            // Full inventory: 5x7 cells, the rifle takes two
            for (int i = 0; i < 40; i++) yield return Press(Key.Digit1);
            Expect(AllItems().Length == 35 - leftovers.Count, $"a full inventory takes no more items, {AllItems().Length}");
            yield return Press(Key.E);
            Expect(duck.gameObject.activeSelf && interactor.Current.Prompt.StartsWith("No space"), "an item stays on the ground when the inventory is full");

            _stats.TakeDamage(1000f, TypeOfDamage.MELEE);
            yield return Frames(10);
            Expect(!rifle.gameObject.activeSelf && duck.gameObject.activeSelf, "death changes nothing in items");
            Object.Destroy(room.gameObject);
            yield return null;
            Expect(duck == null && rifle != null, "items on the ground disappear with their floor");
        }

        // Pictures to look at, only with the -pictures argument
        private static IEnumerator SavePicture(string name)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-pictures");
            if (index < 0) yield break;

            var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            Camera camera = Camera.main;
            var target = new RenderTexture(1920, 1080, 24);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 0.31f;
            camera.targetTexture = target;
            int mask = camera.cullingMask;
            camera.cullingMask |= 1 << canvas.gameObject.layer;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0f, 0f, target.width, target.height), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;
            camera.cullingMask = mask;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(arguments[index + 1], name + ".png"), picture.EncodeToPNG());
            Object.Destroy(target);
            Object.Destroy(picture);
            yield return null;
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
                    // Enough to get to the wall from everywhere
                    yield return Frames(180);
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

        // Eight enemies start on one side of a standing player
        private static IEnumerator CheckSquad()
        {
            foreach (string kind in new[] { "Chaser", "Flying Melee", "mixed" })
            {
                Room room = CreateRoom("Room13");
                Vector3 center = room.transform.position + new Vector3(0f, 0f, -9f);
                yield return Place(center);
                _stats.IsInvulnerable = true;
                var enemies = new List<EnemyBase>();
                EnemyBase[] prefabs = LevelValidator.Prefabs<EnemyBase>().Where(p => kind == "mixed" || p.name == kind).ToArray();
                for (int i = 0; i < 8; i++)
                {
                    EnemyBase prefab = prefabs[i % prefabs.Length];
                    EnemyBase enemy = Object.Instantiate(prefab, center + new Vector3(i * 1.5f - 5f, prefab.IsFlying ? 4f : prefab.SpawnHeight, 18f), Quaternion.identity);
                    enemy.Initialize(_player.transform, room);
                    enemy.Activate();
                    enemies.Add(enemy);
                }

                yield return Frames(300);
                float worstGap = 0f;
                int mostClose = 0;
                float moved = 0f;
                for (int i = 0; i < 10; i++)
                {
                    List<EnemyBase> alive = enemies.Where(e => e != null).ToList();
                    List<float> angles = alive.Select(e => EnemySquad.AngleAround(_player.transform.position, e.transform.position)).OrderBy(a => a).ToList();
                    float gap = angles[0] + 360f - angles[angles.Count - 1];
                    for (int j = 1; j < angles.Count; j++) gap = Mathf.Max(gap, angles[j] - angles[j - 1]);
                    worstGap = Mathf.Max(worstGap, gap);
                    mostClose = Mathf.Max(mostClose, alive.Count(e => Vector3.Distance(e.transform.position, _player.transform.position) < 3f));
                    Dictionary<EnemyBase, Vector3> before = alive.ToDictionary(e => e, e => e.transform.position);
                    yield return Frames(25);
                    moved += alive.Where(e => e != null).Average(e => Vector3.Distance(e.transform.position, before[e])) / 10f;
                }
                if (kind != "mixed")
                {
                    Expect(worstGap < 130f, $"{kind}: the group is around the player, biggest gap {worstGap:F0} degrees");
                    Expect(mostClose <= EnemySquad.GetMaxAttackers(8), $"{kind}: at most {mostClose} of 8 close to the player at once");
                }
                Expect(moved > 0.3f, $"{kind}: enemies keep moving, {moved * 2f:F1} m/s on average");

                foreach (EnemyBase enemy in enemies.Where(e => e != null)) Object.Destroy(enemy.gameObject);
                foreach (Projectile projectile in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Object.Destroy(projectile.gameObject);
                _stats.IsInvulnerable = false;
                Object.Destroy(room.gameObject);
                yield return null;
            }
        }

        private static IEnumerator CheckLight()
        {
            Expect(Object.FindObjectsByType<Light>(FindObjectsSortMode.None).All(l => l.type != LightType.Directional), "no light from the outside");
            var texture = new RenderTexture(320, 180, 24);
            var camera = new GameObject("Light camera").AddComponent<Camera>();
            camera.CopyFrom(Camera.main);
            camera.targetTexture = texture;
            camera.enabled = false;

            for (int round = 0; round < 3; round++)
            {
                if (round > 0)
                {
                    _floor.GoToNextFloor();
                    yield return Frames(5);
                }
                foreach (MonoBehaviour area in _floor.Generator.Rooms.Cast<MonoBehaviour>().Concat(_floor.Generator.Transitions))
                {
                    var lights = area.GetComponent<AreaLights>();
                    Vector3 eye = lights.Lamps[0].transform.position + Vector3.down * 1.2f;
                    float lit = Brightness(camera, texture, eye);
                    foreach (Light lamp in lights.Lamps) lamp.enabled = false;
                    foreach (Transform shade in area.transform.Find("Lamps")) shade.gameObject.SetActive(false);
                    float dark = Brightness(camera, texture, eye);
                    foreach (Light lamp in _floor.Generator.GetComponentsInChildren<Light>()) lamp.enabled = false;
                    float ambient = Brightness(camera, texture, eye);
                    foreach (Light lamp in _floor.Generator.GetComponentsInChildren<Light>(true)) lamp.enabled = true;
                    foreach (Transform shade in area.transform.Find("Lamps")) shade.gameObject.SetActive(true);
                    // Open doors show lit neighbours, so a small difference is fine
                    if (dark > ambient + 0.03f || lit < ambient * 1.5f)
                        Fail($"{area.name}: brightness {lit:F3}, with own lamps off {dark:F3}, with all lamps off {ambient:F3}");
                }
            }
            Expect(true, "every room and corridor is lit only by its own lamps");
            Object.Destroy(camera.gameObject);
            Object.Destroy(texture);

            foreach (Room prefab in LevelValidator.Prefabs<Room>())
            {
                Room room = CreateRoom(prefab.name);
                foreach (Wall wall in room.Walls) wall.SetOpen(false);
                var lights = room.GetComponent<AreaLights>();
                lights.Separate(20);
                yield return Place(SpawnPointPlacer.GetDoorFloor(room.Walls[0].GetConnector()));
                LookAlong(room.Bounds.bounds.center - _player.transform.position);
                yield return Frames(4);
                yield return SavePicture($"light {prefab.name}");
                Object.Destroy(room.gameObject);
                yield return null;
            }
            yield return SavePictureOfCorridors();
        }

        private static IEnumerator SavePictureOfCorridors()
        {
            foreach (Transition prefab in LevelValidator.Prefabs<Transition>())
            {
                _nextRoomX += 100f;
                Transition corridor = Object.Instantiate(prefab, new Vector3(_nextRoomX, 0f, 0f), Quaternion.identity);
                corridor.GetComponent<AreaLights>().Separate(20);
                Physics.SyncTransforms();
                yield return Place(corridor.EntryDoor.transform.position - corridor.EntryDoor.transform.forward * 0.7f + Vector3.down * 1.5f);
                LookAlong(-corridor.EntryDoor.transform.forward);
                yield return Frames(4);
                yield return SavePicture($"light {prefab.name}");
                Object.Destroy(corridor.gameObject);
                yield return null;
            }
        }

        // Average of four directions and the floor
        private static float Brightness(Camera camera, RenderTexture texture, Vector3 eye)
        {
            var picture = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            float sum = 0f;
            foreach (Quaternion rotation in new[] { Quaternion.Euler(15f, 0f, 0f), Quaternion.Euler(15f, 90f, 0f), Quaternion.Euler(15f, 180f, 0f),
                         Quaternion.Euler(15f, 270f, 0f), Quaternion.Euler(90f, 0f, 0f) })
            {
                camera.transform.SetPositionAndRotation(eye, rotation);
                camera.Render();
                RenderTexture.active = texture;
                picture.ReadPixels(new Rect(0f, 0f, texture.width, texture.height), 0, 0);
                RenderTexture.active = null;
                sum += picture.GetPixels32().Average(p => (p.r + p.g + p.b) / 765f);
            }
            Object.Destroy(picture);
            return sum / 5f;
        }

        private static IEnumerator CheckMenu()
        {
            bool hadSetting = PlayerPrefs.HasKey(GameSettings.SensitivityKey);
            float oldSetting = GameSettings.MouseSensitivity;
            // The current host disappears together with the scene
            _host = new GameObject("Checks").AddComponent<SpawnPoint>();
            Object.DontDestroyOnLoad(_host.gameObject);
            bool isDone = false;
            _host.StartCoroutine(Guard(PlayMenu(() => isDone = true)));
            for (int i = 0; i < 600 && !isDone; i++) yield return null;
            // Not reached, this coroutine ends with the scene
            yield break;

            IEnumerator PlayMenu(Action finish)
            {
                SceneManager.LoadScene(0);
                yield return Frames(5);
                Expect(SceneManager.GetActiveScene().name == "MainMenu", "the menu is the first scene");
                Expect(Cursor.visible && Cursor.lockState == CursorLockMode.None, "the cursor is visible in the menu");
                yield return SaveMenuPicture("menu main");

                yield return ClickButton("Options");
                Expect(GameObject.Find("Sensitivity") != null && GameObject.Find("Start") == null, "options open");
                GameSettings.MouseSensitivity = 1f;
                yield return ClickButton("More");
                yield return ClickButton("More");
                yield return ClickButton("Less");
                Expect(Mathf.Approximately(GameSettings.MouseSensitivity, 1.1f) &&
                       GameObject.Find("Sensitivity").GetComponent<TMP_Text>().text == "mouse 110%", "mouse sensitivity changes");
                yield return SaveMenuPicture("menu options");
                yield return ClickButton("Back");
                Expect(GameObject.Find("Start") != null, "back to the main page");

                GameSettings.MouseSensitivity = oldSetting;
                if (!hadSetting) PlayerPrefs.DeleteKey(GameSettings.SensitivityKey);

                yield return ClickButton("Start");
                yield return Frames(30);
                _floor = Object.FindFirstObjectByType<FloorManager>();
                Expect(SceneManager.GetActiveScene().name == "SampleScene" && _floor != null && _floor.CurrentFloor == 1, "start begins the game");
                Expect(Cursor.lockState == CursorLockMode.Locked || !Cursor.visible, "the cursor is hidden in the game");
                finish();
                Debug.Log($"[CHECK] Play checks finished, failed: {_failed}");
                EditorApplication.Exit(_failed == 0 ? 0 : 1);
            }
        }

        private static IEnumerator ClickButton(string name)
        {
            Vector2 position = ScreenCenter(GameObject.Find(name).GetComponent<RectTransform>());
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = position });
            yield return Frames(3);
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = position }.WithButton(MouseButton.Left));
            yield return Frames(3);
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = position });
            yield return Frames(3);
        }

        private static IEnumerator SaveMenuPicture(string name)
        {
            Camera.main.cullingMask = 1 << 5;
            yield return SavePicture(name);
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

                room.GetComponent<AreaLights>().SetShadows(true);
                LookAlong(room.transform.position - spot);
                yield return Frames(3);
                yield return SavePicture($"arena {room.name}");
                Debug.Log($"[CHECK] {room.name}: drawing a 1920x1080 picture with all shadows takes {MeasureDrawing():F1} ms");

                foreach (EnemyBase enemy in room.Encounter.Alive.ToList()) enemy.GetComponent<EntityStats>().Kill();
                yield return null;
                Expect(room.IsCleared, $"{room.name}: cleared after the last kill");
                _stats.IsInvulnerable = false;
                Object.Destroy(room.gameObject);
                yield return null;
            }
        }

        // Reading one pixel waits for the graphics card
        private static double MeasureDrawing()
        {
            var target = new RenderTexture(1920, 1080, 24);
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            Camera camera = Camera.main;
            camera.targetTexture = target;
            var watch = new System.Diagnostics.Stopwatch();
            const int count = 30;
            for (int i = -5; i < count; i++)
            {
                if (i == 0) watch.Start();
                camera.Render();
                RenderTexture.active = target;
                pixel.ReadPixels(new Rect(0f, 0f, 1f, 1f), 0, 0);
            }
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.Destroy(target);
            Object.Destroy(pixel);
            return watch.Elapsed.TotalMilliseconds / count;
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
                (int min, int max) = SpawnCalculator.GetLimits(room.Category, points, difficulty, _floor.CurrentFloor);
                if (count < min || count > max) Fail($"{room.name}: {count} enemies, expected {min}-{max}");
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
