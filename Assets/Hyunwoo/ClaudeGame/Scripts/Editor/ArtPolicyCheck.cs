using System.Collections.Generic;
using System.Text;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 그림 방침 검사: 실사 로우폴리 (저장소 맨 위 AGENTS.md, 예외 없음).
    //
    // 씬에 세운 빌보드(RaycastSprite2D)를 훑어, 부피 있는 물체를 빌보드 한 장으로 세운 것으로 보이는 것을 찾는다.
    // 빌보드는 늘 플레이어 쪽으로 돌아서 옆에서 봐도 같은 그림이고, 벽·유리 옆에서는 그림 폭만큼 벽 너머로 삐져나온다.
    // 그래서 납작한 것(종이·기록물·바닥 자국)과 팀원이 그린 캐릭터 그림만 빌보드로 둔다. 나머지는 RaycastBox2D·RaycastMesh2D 입체로 만든다.
    //
    // 병원 맵·옛 씬을 다시 지을 때마다 빌드 보고 끝에 붙는다. 경고가 나오면 그 물체를 입체로 바꾼다 (LowPolyFixtures, LowPolyProp, LowPolyPlant).
    internal static class ArtPolicyCheck
    {
        // 팀원 폴더: 담당자가 그린 그림(캐릭터)은 그대로 둔다
        private static readonly string[] TeamFolders = { "Assets/JUN/", "Assets/Seonho/", "Assets/Seokmin/", "Assets/PSW/" };

        // 납작해서 빌보드로 둬도 되는 그림 이름 조각
        private static readonly string[] FlatNames =
        {
            "paper", "record", "item_", "img_", "doc", "decal", "blood", "scrawl", "note", "memo", "photo", "card", "watcher", "monster", "enemy"
        };

        internal static bool Allowed(RaycastSprite2D sprite)
        {
            if (sprite == null || sprite.Image == null || sprite.Document != null) return true;
            if (sprite.GetComponent<RecordPickup>() != null || sprite.GetComponentInParent<RecordPickup>() != null) return true;
            string path = AssetDatabase.GetAssetPath(sprite.Image).Replace('\\', '/');
            foreach (string folder in TeamFolders)
                if (path.StartsWith(folder))
                    return true;
            if (path.Contains("/Monster/")) return true;
            string name = sprite.Image.name.ToLowerInvariant();
            foreach (string flat in FlatNames)
                if (name.Contains(flat))
                    return true;
            return false;
        }

        // 의심 가는 빌보드 목록 (씬 경로 · 그림 이름)
        internal static List<string> Check(Scene scene)
        {
            var found = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (RaycastSprite2D sprite in root.GetComponentsInChildren<RaycastSprite2D>(true))
                if (!Allowed(sprite))
                    found.Add($"{PathOf(sprite.transform)} · {sprite.Image.name}");
            return found;
        }

        // 빌드 보고에 붙일 글. 문제가 없으면 한 줄.
        internal static string Report(Scene scene)
        {
            List<string> found = Check(scene);
            if (found.Count == 0) return "그림 방침 검사: 부피 있는 물체로 보이는 빌보드 없음.";
            var sb = new StringBuilder();
            sb.AppendLine($"그림 방침 검사: 빌보드 {found.Count}개가 부피 있는 물체로 보인다. 입체(RaycastBox2D·LowPolyProp·LowPolyPlant)로 바꿀 것 (AGENTS.md):");
            foreach (string f in found) sb.AppendLine("  - " + f);
            Debug.LogWarning(sb.ToString());
            return sb.ToString();
        }

        [MenuItem("Tools/Claude Game/그림 방침/열린 씬 검사")]
        private static void CheckOpenScenes()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                sb.AppendLine(scene.path + ": " + Report(scene));
            }
            Debug.Log(sb.ToString());
        }

        private static string PathOf(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
            return path;
        }
    }
}
