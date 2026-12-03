using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 씬 창에서 손으로 고친 배치를 다시 지어도 남긴다.
    //
    // 빌더는 소품·벽 장식·조명·기록·아이템·소리 묶음의 물건마다 PlacedObject 이름표(묶음/이름@처음 자리)를 붙이고,
    // 다시 지을 때 옛 레벨에서 다음을 읽어 새 레벨에 그대로 옮긴다.
    // - 옮기거나 돌리거나 크기를 바꾼 물건: 같은 이름표의 새 물건을 그 자리로 옮긴다.
    // - 지운 물건: 새로 만들지 않는다.
    // - 묶음 안에서 복제하거나 새로 놓은 물건: "Left/직접 놓은 오브젝트"로 옮겨 그대로 둔다. 이 묶음은 빌더가 건드리지 않는다.
    // - "직접 놓은 오브젝트"로 끌어다 놓은 빌더 물건: 빌더가 더 만들지 않고 옮겨 놓은 것을 쓴다(컴포넌트 값까지 고칠 때).
    // 코드에서 물건의 이름이나 처음 자리를 바꾸면 이름표도 바뀌어서, 그 물건에 대해 손으로 고친 것은 잊힌다.
    public static partial class IntroBuilder
    {
        internal const string UserObjectsName = "직접 놓은 오브젝트";
        private const string HallLightsName = "Hall Lights (홀 진입 시 켜짐)";

        // 직속 자식 하나하나가 물건인 묶음 (레벨 뿌리 기준 경로)
        private static readonly string[] PlacementGroups =
            { "Props", "Wall Decor", "Lights", "Lights/" + HallLightsName, "Records", "Items", "Ambient Sounds" };

        private sealed class PlacementEdits
        {
            public readonly Dictionary<string, (Vector3 position, float angle, Vector3 scale)> Moved = new();
            public readonly HashSet<string> Removed = new();
            public readonly HashSet<string> Adopted = new();
            public int Kept;
            // 빌더가 건 액자에 팀이 인스펙터에서 넣은 그림 (빌더 그림 pic_*이 아닌 것)
            public readonly Dictionary<string, Texture2D> Pictures = new();
        }

        private static Transform UserObjects(Scene scene)
        {
            Transform left = Find(scene, "Left").transform;
            Transform user = left.Find(UserObjectsName);
            if (user != null) return user;
            var go = new GameObject(UserObjectsName);
            go.transform.SetParent(left, false);
            return go.transform;
        }

        private static bool IsPlacementGroup(Transform t) => t.name == HallLightsName && t.parent != null && t.parent.name == "Lights";

        private static PlacementEdits CapturePlacementEdits(Scene scene)
        {
            var edits = new PlacementEdits();
            Transform user = UserObjects(scene);
            foreach (PlacedObject placed in user.GetComponentsInChildren<PlacedObject>(true))
                if (!string.IsNullOrEmpty(placed.Key)) edits.Adopted.Add(placed.Key);

            // 이름표 목록이 없는 레벨은 이 기능 전에 지은 것이다. 비교할 기준이 없으니 그대로 다시 짓는다.
            Transform level = Find(scene, "Left").transform.Find(LevelName);
            var registry = level != null ? level.GetComponent<PlacedObjectRegistry>() : null;
            if (registry == null) return edits;

            var seen = new HashSet<string>();
            foreach (string path in PlacementGroups)
            {
                Transform group = level.Find(path);
                if (group == null) continue;
                foreach (Transform child in group.Cast<Transform>().ToArray())
                {
                    if (IsPlacementGroup(child)) continue;
                    var placed = child.GetComponent<PlacedObject>();
                    if (placed == null || string.IsNullOrEmpty(placed.Key) || !seen.Add(placed.Key))
                    {
                        // 씬에서 새로 놓았거나 복제한 물건. 이름표를 떼고 사용자 묶음으로 옮긴다.
                        if (placed != null) placed.Forget();
                        child.SetParent(user, true);
                        edits.Kept++;
                        continue;
                    }
                    if (placed.Edited) edits.Moved[placed.Key] = (child.localPosition, child.localEulerAngles.z, child.localScale);
                    if (child.TryGetComponent(out PictureFrame frame) && frame.Picture != null && !IsBuilderPicture(frame.Picture))
                        edits.Pictures[placed.Key] = frame.Picture;
                }
            }

            foreach (string key in registry.Keys)
                if (!seen.Contains(key) && !edits.Adopted.Contains(key)) edits.Removed.Add(key);
            return edits;
        }

        private static void ApplyPlacementEdits(Ctx c, PlacementEdits edits)
        {
            var keys = new List<string>();
            var counts = new Dictionary<string, int>();
            int moved = 0, removed = 0, adopted = 0, pictures = 0;
            foreach (string path in PlacementGroups)
            {
                Transform group = c.Level.Find(path);
                if (group == null) continue;
                foreach (Transform child in group.Cast<Transform>().ToArray())
                {
                    if (IsPlacementGroup(child)) continue;
                    Vector3 p = child.localPosition;
                    string key = path + "/" + child.name + "@" +
                                 p.x.ToString("F2", CultureInfo.InvariantCulture) + "," + p.y.ToString("F2", CultureInfo.InvariantCulture);
                    int n = counts.TryGetValue(key, out int seen) ? seen + 1 : 0;
                    counts[key] = n;
                    if (n > 0) key += "#" + n;

                    var placed = child.GetComponent<PlacedObject>();
                    if (placed == null) placed = child.gameObject.AddComponent<PlacedObject>();
                    placed.Stamp(key);
                    keys.Add(key);

                    if (edits.Adopted.Contains(key))
                    {
                        Object.DestroyImmediate(child.gameObject);
                        adopted++;
                    }
                    else if (edits.Removed.Contains(key))
                    {
                        Object.DestroyImmediate(child.gameObject);
                        removed++;
                    }
                    else if (edits.Moved.TryGetValue(key, out var edit))
                    {
                        child.localPosition = edit.position;
                        child.localEulerAngles = new Vector3(0f, 0f, edit.angle);
                        child.localScale = edit.scale;
                        moved++;
                    }

                    if (child != null && edits.Pictures.TryGetValue(key, out Texture2D picture) && child.TryGetComponent(out PictureFrame frame))
                    {
                        frame.SetPicture(picture);
                        pictures++;
                    }
                }
            }
            c.Level.gameObject.AddComponent<PlacedObjectRegistry>().SetKeys(keys);
            Report.AppendLine($"손으로 고친 배치: 옮김 {moved}, 지움 {removed}, 직접 놓은 오브젝트로 넘어간 것 {adopted}, 새로 옮겨 둔 것 {edits.Kept}, " +
                              $"액자 그림 {pictures} (전체 {keys.Count})");
        }

        // 빌더가 그린 액자 그림(Intro/Textures/pic_*)이면 다시 지을 때 코드 값을 따른다. 그 밖의 그림은 팀이 넣은 것이라 남긴다.
        private static bool IsBuilderPicture(Texture2D picture)
        {
            string path = UnityEditor.AssetDatabase.GetAssetPath(picture);
            return string.IsNullOrEmpty(path) || path.StartsWith(Tex + "pic_");
        }
    }
}
