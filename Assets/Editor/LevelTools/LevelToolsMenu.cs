using System;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LevelTools
{
    public static class LevelToolsMenu
    {
        [MenuItem("Tools/CHIMERA/Rebuild catalog rooms and transitions")]
        public static void RebuildFromMenu()
        {
            bool confirmed = EditorUtility.DisplayDialog("Rebuild rooms",
                "Room02-Room16 and Transition03-Transition08 will be built from scratch. Manual changes in these prefabs will be lost.",
                "Rebuild", "Cancel");
            if (!confirmed || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string scene = EditorSceneManager.GetActiveScene().path;
            Rebuild();
            if (!string.IsNullOrEmpty(scene)) EditorSceneManager.OpenScene(scene);
        }

        /// <summary>After changing a room by hand: new NavMesh, the spawn points stay as they are.</summary>
        [MenuItem("Tools/CHIMERA/Rebake selected room")]
        public static void RebakeSelected()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string scene = EditorSceneManager.GetActiveScene().path;

            foreach (GameObject selected in Selection.gameObjects)
            {
                string path = AssetDatabase.GetAssetPath(selected);
                if (string.IsNullOrEmpty(path) || selected.GetComponent<Room>() == null) continue;

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                var room = instance.GetComponent<Room>();
                RoomBuilder.BakeNavMesh(room, room.Bounds.size - Vector3.one * 2f);
                PrefabUtility.ApplyPrefabInstance(instance, InteractionMode.AutomatedAction);
                Debug.Log($"[TOOL] Baked {path}");
            }

            if (!string.IsNullOrEmpty(scene)) EditorSceneManager.OpenScene(scene);
        }

        [MenuItem("Tools/CHIMERA/Rebake selected room", true)]
        private static bool CanRebakeSelected() => Selection.activeGameObject != null && Selection.activeGameObject.GetComponent<Room>() != null;

        public static void Rebuild()
        {
            foreach (Func<TransitionBuilder> create in TransitionCatalog.All())
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                create().Save();
            }
            foreach (Func<RoomBuilder> create in RoomCatalog.All())
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                create().Save();
            }
            LampPlacer.AddMissing();
            AssetDatabase.SaveAssets();
            Debug.Log("[TOOL] Rooms and transitions rebuilt");
        }
    }
}
