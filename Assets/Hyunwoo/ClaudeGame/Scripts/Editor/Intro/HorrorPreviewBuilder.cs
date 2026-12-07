using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    internal static class HorrorPreviewBuilder
    {
        internal const string ScenePath = "Assets/Hyunwoo/Scene2/RealHyunzun_Main_Horror.unity";
        private const string RootName = "Horror Preview";
        public static string LastReport { get; private set; } = "";

        [MenuItem("Tools/Hyunwoo/Build Horror Preview")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("플레이를 종료한 뒤 연출 복사본을 열어 주세요.");

            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("열린 씬에 저장하지 않은 수정이 있습니다. 먼저 저장해 주세요.");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            try
            {
                foreach (GameObject item in scene.GetRootGameObjects())
                    if (item.name == RootName && item.GetComponentInChildren<HorrorGrateImpact>(true))
                        UnityEngine.Object.DestroyImmediate(item);
                Transform root = new GameObject(RootName).transform;
                string grate = HorrorGrateSetup.Build(root);
                string cctv = HorrorCctvSetup.Build(root);
                string screen = HorrorScreenSetup.Build(root);
                string artReport = ArtPolicyCheck.Report(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("공포 연출 씬을 저장하지 못했습니다.");
                LastReport = "공포 연출 씬 저장 완료.\n" + grate + "\n" + cctv + "\n" + screen + "\n" + artReport;
                Debug.Log(LastReport);
            }
            catch
            {
                // Only our clean, disposable copy is open at this point.
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                throw;
            }
        }
    }
}
