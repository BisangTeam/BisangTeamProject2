using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    [InitializeOnLoad]
    internal static class VentScenePreview
    {
        private const string MenuPath = "Tools/Claude Game/씬 창에 환풍구 경로 보기";
        private const string FramePath = "Tools/Claude Game/환풍구 전체 위치 보기";
        private const string PrefKey = "ClaudeGame.VentScenePreview";

        private static readonly Color Duct = new Color32(70, 199, 233, 108);
        private static readonly Color Edge = new Color32(139, 232, 249, 235);
        private static readonly Color Grate = new Color32(255, 212, 90, 215);
        private static readonly Color Entrance = new Color32(88, 245, 154, 255);
        private static readonly Color Bars = new Color32(255, 139, 80, 255);
        private static readonly Vector3[] Corners = new Vector3[4];
        private static VentNetwork[] networks;
        private static bool visible;

        static VentScenePreview()
        {
            visible = EditorPrefs.GetBool(PrefKey, true);
            EditorApplication.hierarchyChanged += () => networks = null;
            SceneView.duringSceneGui += Draw;
        }

        [MenuItem(MenuPath, priority = 31)]
        private static void Toggle()
        {
            visible = !visible;
            EditorPrefs.SetBool(PrefKey, visible);
            SceneView.RepaintAll();
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateToggle()
        {
            Menu.SetChecked(MenuPath, visible);
            return true;
        }

        private static VentNetwork[] Networks =>
            networks ??= Object.FindObjectsByType<VentNetwork>(FindObjectsSortMode.None);

        private static bool IsVisible(VentNetwork network) =>
            network != null && network.isActiveAndEnabled && network.Ready &&
            StageUtility.GetCurrentStageHandle().Contains(network.gameObject) &&
            !SceneVisibilityManager.instance.IsHidden(network.gameObject);

        [MenuItem(FramePath, true)]
        private static bool CanFrame() => System.Array.Exists(Networks, IsVisible);

        [MenuItem(FramePath, priority = 32)]
        private static void Frame()
        {
            Bounds bounds = default;
            bool found = false;
            foreach (VentNetwork network in Networks)
            {
                if (!IsVisible(network)) continue;
                for (int y = 0; y < network.Height; y++)
                for (int x = 0; x < network.Width; x++)
                {
                    if (network.At(x, y) == VentNetwork.Cell.Solid) continue;
                    var cell = new Bounds(network.Center(new Vector2Int(x, y)), Vector2.one * network.CellSize);
                    if (found) bounds.Encapsulate(cell);
                    else bounds = cell;
                    found = true;
                }
            }
            if (!found) return;
            if (!visible) Toggle();
            var sceneView = EditorWindow.GetWindow<SceneView>();
            sceneView.in2DMode = true;
            sceneView.Frame(bounds, false);
        }

        private static void Draw(SceneView sceneView)
        {
            if (!visible || Event.current.type != EventType.Repaint) return;
            var previousDepth = Handles.zTest;
            using var scope = new Handles.DrawingScope(Color.white, Matrix4x4.identity);
            Handles.zTest = CompareFunction.Always;
            try
            {
                foreach (VentNetwork network in Networks)
                {
                    if (!IsVisible(network)) continue;
                    DrawNetwork(network);
                }
            }
            finally
            {
                Handles.zTest = previousDepth;
            }
        }

        private static void DrawNetwork(VentNetwork network)
        {
            float half = network.CellSize * 0.5f;
            for (int y = 0; y < network.Height; y++)
            for (int x = 0; x < network.Width; x++)
            {
                VentNetwork.Cell kind = network.At(x, y);
                if (kind == VentNetwork.Cell.Solid) continue;
                Vector2 center = network.Center(new Vector2Int(x, y));
                Corners[0] = center + new Vector2(-half, -half);
                Corners[1] = center + new Vector2(-half, half);
                Corners[2] = center + new Vector2(half, half);
                Corners[3] = center + new Vector2(half, -half);
                Handles.color = Color.white;
                Handles.DrawSolidRectangleWithOutline(Corners, kind == VentNetwork.Cell.Grate ? Grate : Duct, Color.clear);
                // 맞닿은 칸 사이에는 선을 생략해 꺾이는 길과 갈림길이 이어져 보이게 한다.
                Handles.color = Edge;
                if (network.At(x - 1, y) == VentNetwork.Cell.Solid) Handles.DrawLine(Corners[0], Corners[1]);
                if (network.At(x, y + 1) == VentNetwork.Cell.Solid) Handles.DrawLine(Corners[1], Corners[2]);
                if (network.At(x + 1, y) == VentNetwork.Cell.Solid) Handles.DrawLine(Corners[2], Corners[3]);
                if (network.At(x, y - 1) == VentNetwork.Cell.Solid) Handles.DrawLine(Corners[3], Corners[0]);
                if (kind == VentNetwork.Cell.Grate)
                {
                    Handles.color = new Color(0.3f, 0.23f, 0.1f);
                    Handles.DrawLine(Vector3.Lerp(Corners[0], Corners[1], 0.33f), Vector3.Lerp(Corners[3], Corners[2], 0.33f));
                    Handles.DrawLine(Vector3.Lerp(Corners[0], Corners[1], 0.67f), Vector3.Lerp(Corners[3], Corners[2], 0.67f));
                }
            }

            foreach (VentMouth mouth in network.Mouths)
            {
                if (mouth != null) DrawMouth(mouth, half);
            }
        }

        private static void DrawMouth(VentMouth mouth, float half)
        {
            Vector2 center = mouth.VentPoint;
            Vector2 end = mouth.Barred ? mouth.PeekPoint : mouth.RoomPoint;
            Vector2 towardsRoom = (end - center).normalized;
            Vector2 side = Vector2.Perpendicular(towardsRoom) * half * 0.7f;
            Handles.color = mouth.Barred ? Bars : Entrance;
            Handles.DrawSolidDisc(center, Vector3.forward, half * 0.72f);
            Handles.DrawLine(center, end, 2f);
            if (mouth.Barred)
            {
                Handles.DrawLine(end - side, end + side, 3f);
            }
            else
            {
                Vector2 back = end - towardsRoom * half;
                Handles.DrawLine(back - side, end, 2f);
                Handles.DrawLine(back + side, end, 2f);
            }

            // 전체 지도에서는 글자들이 겹치므로 한 칸이 충분히 크게 보일 때만 이름을 쓴다.
            Vector2 left = HandleUtility.WorldToGUIPoint(center - Vector2.right * half);
            Vector2 right = HandleUtility.WorldToGUIPoint(center + Vector2.right * half);
            if (Vector2.Distance(left, right) >= 22f)
                Handles.Label(center + Vector2.up * half, mouth.RoomName, EditorStyles.whiteBoldLabel);
        }
    }
}
