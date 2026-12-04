using System.Linq;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 뇌의 지도 (BrainMap, 2026-12-04). 석민의 미니맵(TileMiniMap) 오브젝트 안에 넣는다.
    // TileMiniMap 스크립트는 그대로 두고 이 씬에서만 그리기를 끈다. 켜고 끄기(BrainModule.miniMapDisplay)와
    // 크기 조절(MineMap.ViewSize)은 원래 연결을 그대로 따른다. 덕트 안에서는 VentMap이 이 지도를 끈다.
    public static partial class IntroBuilder
    {
        private const string BrainMapName = "Brain Map (뇌 지도)";
        // 게임 화면(480×270)에서 64픽셀. 한 칸 = 4픽셀
        private const float BrainMapSize = 256f;

        private static BrainMap WireBrainMap(Ctx c)
        {
            TileMiniMap mini = c.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TileMiniMap>(true)).FirstOrDefault();
            if (mini == null)
            {
                Report.AppendLine("뇌 지도: TileMiniMap을 못 찾았다.");
                return null;
            }
            Transform old = mini.transform.Find(BrainMapName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            mini.enabled = false;
            mini.rectTransform.sizeDelta = new Vector2(BrainMapSize, BrainMapSize);
            // 커진 만큼 조금 내려 오른쪽 위 안내 글자(기록물 [J])를 가리지 않게 한다
            mini.rectTransform.anchoredPosition = new Vector2(-12f, -52f);

            var go = new GameObject(BrainMapName, typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = mini.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(mini.transform, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var map = go.AddComponent<BrainMap>();
            map.raycastTarget = false;

            var miniSo = new SerializedObject(mini);
            var fog = miniSo.FindProperty("fog").objectReferenceValue as MiniMapFog;
            S(map, "fog", fog);
            S(map, "zoom", miniSo.FindProperty("zoom").objectReferenceValue);
            S(map, "player", c.Player.transform);
            S(map, "walls", miniSo.FindProperty("walls").objectReferenceValue);
            S(map, "floor", fog != null ? new SerializedObject(fog).FindProperty("floor").objectReferenceValue : null);
            if (fog == null) Report.AppendLine("뇌 지도: MiniMapFog가 없어 가 본 곳을 구분하지 못한다.");
            return map;
        }
    }
}
