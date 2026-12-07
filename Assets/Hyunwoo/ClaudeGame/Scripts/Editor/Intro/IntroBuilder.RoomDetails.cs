using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    public static partial class IntroBuilder
    {
        public const string FurnishedScenePath = "Assets/Hyunwoo/Scene2/Furnished/RealHyunzun_Main.unity";
        private const string RoomDetailsRoot = "Room Furnishings";

        [MenuItem("Tools/Claude Game/소품 배치 복사본/소품 다시 배치")]
        public static void RebuildFurnishedRooms()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != FurnishedScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("소품을 배치할 복사본 씬을 편집 모드에서 열어 주세요.");

            Transform level = Find(scene, "Left/" + LevelName).transform;
            Transform previous = level.Find(RoomDetailsRoot);
            Transform root = Go(RoomDetailsRoot, level, Vector2.zero).transform;
            try
            {
                var c = new Ctx { Scene = scene, Level = root };
                c.Props = Go("Zone 1 (병동부)", root, Vector2.zero).transform;
                AddWardRoomDetails(c);
                c.Props = Go("Clinical", root, Vector2.zero).transform;
                AddClinicalRoomDetails(c);
                c.Props = Go("Intro and B2 (도입부와 지하 연구부)", root, Vector2.zero).transform;
                AddSupportRoomDetails(c);
            }
            catch
            {
                Object.DestroyImmediate(root.gameObject);
                throw;
            }

            if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "방 소품 다시 배치");
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log(ArtPolicyCheck.Report(scene));
        }

        [MenuItem("Tools/Claude Game/소품 배치 복사본/소품 다시 배치", true)]
        private static bool CanRebuildFurnishedRooms() =>
            !EditorApplication.isPlayingOrWillChangePlaymode && SceneManager.GetActiveScene().path == FurnishedScenePath;
    }
}
