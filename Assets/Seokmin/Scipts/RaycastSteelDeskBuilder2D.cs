using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Hyunwoo.Raycasting2D.Scripts
{
    // 벽에 붙이는 낡은 철제 회색 책상 (서랍 기둥 + 무릎 공간 + 가운데 얇은 서랍 + 뒷판)
    // + 책상 위 CCTV 보안실 소품 (모니터 5대, 녹화기, 키보드, 머그컵, 클립보드, 스탠드, 서류).
    // 기존 RaycastBox2D / RaycastSprite2D만 사용한다.
    // 빈 GameObject에 붙이고 인스펙터 ⋮ 메뉴 → "책상 박스 만들기".
    //
    // 기준점(피벗) = 책상 "뒷면 가운데". 벽선 위에 두면 책상이 +up 방향(방 쪽)으로 튀어나온다.
    // 가로·깊이는 칸 단위(맵 1칸 = 1), 높이는 m 단위.
    //
    // 텍스처: 칸을 비워두면 Assets/Resources/RaycastDesk/ 폴더에서 같은 이름의 PNG를 자동으로 찾는다.
    //         에디터에서 만들 때 Read/Write, Point 필터, 압축 없음도 자동으로 맞춰 준다.
    public class RaycastSteelDeskBuilder2D : MonoBehaviour
    {
        [Header("크기")]
        [Tooltip("가로 길이 (칸)")]
        [SerializeField, Min(0.3f)] private float widthCells = 1f;
        [Tooltip("벽에서 튀어나온 깊이 (칸)")]
        [SerializeField, Min(0.1f)] private float depthCells = 0.5f;
        [Tooltip("책상 높이 (m)")]
        [SerializeField, Min(0.3f)] private float heightMeters = 0.76f;
        [Tooltip("벽 높이 1이 실제로 몇 m인지 (높이를 m로 적어두고 이걸로 나눈다)")]
        [SerializeField, Min(0.5f)] private float metersPerUnit = 2.7f;

        [Header("텍스처 (비우면 Resources/RaycastDesk/에서 자동으로 찾음)")]
        [SerializeField] private Texture2D top;            // desk_top            상판 (긁힘, 서류, 컵 자국, 녹)
        [SerializeField] private Texture2D edge;           // desk_edge           상판 두께면
        [SerializeField] private Texture2D pedestalFront;  // desk_ped_front      서랍 3단
        [SerializeField] private Texture2D side;           // desk_side           옆판 (찌그러짐, 녹물)
        [SerializeField] private Texture2D panel;          // desk_panel          무릎 공간 뒷판 (통풍구)
        [SerializeField] private Texture2D centerDrawer;   // desk_center_drawer  가운데 얇은 서랍

        [Header("CCTV 소품 텍스처 (비우면 Resources/RaycastDesk/에서 자동으로 찾음)")]
        [SerializeField] private Texture2D cctvMain;       // cctv_main           가운데 큰 모니터 (4분할 평면도)
        [SerializeField] private Texture2D cam1;           // cctv_cam1           CAM 01 복도
        [SerializeField] private Texture2D cam2;           // cctv_cam2           CAM 02 벤치
        [SerializeField] private Texture2D cam3;           // cctv_cam3           CAM 03 병실 창
        [SerializeField] private Texture2D cam4;           // cctv_cam4           CAM 04 접수대
        [SerializeField] private Texture2D caseSide;       // crt_case_side       모니터 옆·뒤 (통풍구)
        [SerializeField] private Texture2D caseTop;        // crt_case_top
        [SerializeField] private Texture2D crtTube;        // crt_tube            모니터 뒤 브라운관 몸통
        [SerializeField] private Texture2D monitorStand;   // monitor_stand       가운데 모니터 받침
        [SerializeField] private Texture2D vcrFront;       // vcr_front           녹화기 (빨간 불)
        [SerializeField] private Texture2D vcrTop;         // vcr_top
        [SerializeField] private Texture2D keyboardTop;    // keyboard_top
        [SerializeField] private Texture2D keyboardSide;   // keyboard_side
        [SerializeField] private Texture2D clipboardTop;   // clipboard_top       메모장 + 펜
        [SerializeField] private Texture2D clipboardSide;  // clipboard_side
        [SerializeField] private Texture2D paperTop;       // paper_top           흩어진 서류
        [SerializeField] private Texture2D mugSprite;      // mug_sprite          머그컵 (빌보드)
        [SerializeField] private Texture2D lampSprite;     // lamp_sprite         스탠드 (빌보드)

        [Header("텍스처 없을 때 색")]
        [SerializeField] private Color32 steelColor = new Color32(128, 134, 138, 255);
        [SerializeField] private Color32 darkSteelColor = new Color32(92, 96, 100, 255);

        [Header("옵션")]
        [Tooltip("서랍 기둥 사이 간격이 이것보다 길면 가운데에 기둥을 하나 더 넣는다 (m)")]
        [SerializeField, Min(0.8f)] private float maxKneeSpace = 2.4f;
        [Tooltip("책상 위에 CCTV 보안실 소품(모니터 5대, 녹화기, 키보드, 컵, 클립보드, 스탠드, 서류)을 올린다")]
        [SerializeField] private bool addProps = true;
        [Tooltip("소품 묶음을 책상 가로 방향(transform.right)으로 옮긴다 (m, 0 = 가운데)")]
        [SerializeField] private float propsOffsetX = 0f;
        [Tooltip("양옆 모니터가 책상 앞 의자에 앉은 사람을 정면으로 보도록 각도를 자동 계산")]
        [SerializeField] private bool sideMonitorsFaceSeat = true;
        [Tooltip("의자(눈) 위치: 책상 앞 모서리에서 몇 m 떨어져 있는지")]
        [SerializeField, Min(0f)] private float seatDistance = 0.6f;
        [Tooltip("자동 계산을 끄면 쓰는 양옆 모니터 각도 (도)")]
        [SerializeField, Range(0f, 60f)] private float sideMonitorAngle = 30f;
        [Tooltip("루트에 BoxCollider2D를 책상 크기로 붙인다. 레이어는 wallMask에 없는 걸로!")]
        [SerializeField] private bool addCollider = true;

        private float M(float meters) => meters / metersPerUnit;

        [ContextMenu("책상 박스 만들기")]
        public void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (!child.name.StartsWith("Box_")) continue;
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }

            Texture2D tTop = Load(top, "desk_top");
            Texture2D tEdge = Load(edge, "desk_edge");
            Texture2D tPedFront = Load(pedestalFront, "desk_ped_front");
            Texture2D tSide = Load(side, "desk_side");
            Texture2D tPanel = Load(panel, "desk_panel");
            Texture2D tCenter = Load(centerDrawer, "desk_center_drawer");

            // 아래는 전부 월드 단위(칸). y = 0 이 벽(뒷면), y = D 가 앞면.
            float L = widthCells, D = depthCells;
            float topThick = M(0.03f);
            float topZ = M(heightMeters) - topThick;       // 상판 아래면 높이
            float pedW = Mathf.Min(M(0.45f), L * 0.3f);
            float backGap = M(0.02f);

            // 상판
            Part("Box_Top", 0f, D * 0.5f, L, D, topZ, topThick, steelColor, tEdge, tEdge, tEdge, tTop);

            // 서랍 기둥 위치: 양 끝 + 간격이 넓으면 가운데에 추가
            var pedX = new List<float> { -L * 0.5f + pedW * 0.5f, L * 0.5f - pedW * 0.5f };
            float span = pedX[1] - pedX[0] - pedW;
            int extra = Mathf.Max(0, Mathf.CeilToInt(span / M(maxKneeSpace)) - 1);
            for (int i = 1; i <= extra; i++)
                pedX.Add(Mathf.Lerp(pedX[0], pedX[1], i / (float)(extra + 1)));
            pedX.Sort();

            float pedDepth = D - backGap - M(0.01f);
            for (int i = 0; i < pedX.Count; i++)
                Part($"Box_Pedestal{i}", pedX[i], backGap + pedDepth * 0.5f, pedW, pedDepth, 0f, topZ, steelColor,
                    tPedFront, tSide, tSide, tSide);

            // 무릎 공간 뒷판 (벽 앞에 얇게)
            float panelBottom = M(0.12f);
            Part("Box_BackPanel", 0f, M(0.04f), L - M(0.02f), M(0.02f), panelBottom, topZ - panelBottom, darkSteelColor,
                tPanel, tPanel, tEdge, tEdge);

            // 기둥 사이마다 상판 밑 얇은 서랍
            float drawerH = M(0.09f), drawerDepth = D - M(0.06f);
            for (int i = 0; i < pedX.Count - 1; i++)
            {
                float x0 = pedX[i] + pedW * 0.5f, x1 = pedX[i + 1] - pedW * 0.5f;
                if (x1 - x0 < M(0.3f)) continue;
                Part($"Box_CenterDrawer{i}", (x0 + x1) * 0.5f, M(0.05f) + drawerDepth * 0.5f, x1 - x0, drawerDepth,
                    topZ - drawerH, drawerH, steelColor, tCenter, tPanel, tSide, tSide);
            }

            if (addProps) BuildCctvProps(D);

            if (addCollider)
            {
                var col = GetComponent<BoxCollider2D>();
                if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
                col.offset = new Vector2(0f, D * 0.5f);
                col.size = new Vector2(L, D);
            }
        }

        // 책상 위 CCTV 보안실 소품. 아래 숫자는 m, x는 책상 가운데 기준(앞에서 봤을 때 왼쪽 = +x), y는 벽에서부터의 거리.
        private void BuildCctvProps(float depthUnits)
        {
            Texture2D tMain = Load(cctvMain, "cctv_main");
            Texture2D tCam1 = Load(cam1, "cctv_cam1"), tCam2 = Load(cam2, "cctv_cam2");
            Texture2D tCam3 = Load(cam3, "cctv_cam3"), tCam4 = Load(cam4, "cctv_cam4");
            Texture2D tCaseSide = Load(caseSide, "crt_case_side"), tCaseTop = Load(caseTop, "crt_case_top");
            Texture2D tTube = Load(crtTube, "crt_tube"), tStand = Load(monitorStand, "monitor_stand");
            Texture2D tVcrFront = Load(vcrFront, "vcr_front"), tVcrTop = Load(vcrTop, "vcr_top");
            Texture2D tKeyTop = Load(keyboardTop, "keyboard_top"), tKeySide = Load(keyboardSide, "keyboard_side");
            Texture2D tClipTop = Load(clipboardTop, "clipboard_top"), tClipSide = Load(clipboardSide, "clipboard_side");
            Texture2D tPaper = Load(paperTop, "paper_top");
            Texture2D tMug = Load(mugSprite, "mug_sprite"), tLamp = Load(lampSprite, "lamp_sprite");

            float h = heightMeters, ox = propsOffsetX;
            float depthM = depthUnits * metersPerUnit;
            float Y(float meters) => Mathf.Min(meters, depthM - 0.05f);   // 책상이 얕아도 앞으로 안 삐져나오게
            float halfM = widthCells * metersPerUnit * 0.5f;
            float X(float meters, float margin) => Mathf.Clamp(ox + meters, -halfM + margin, halfM - margin); // 책상이 짧아도 옆으로 안 삐져나오게

            var dark = new Color32(42, 44, 46, 255);
            var paper = new Color32(184, 176, 154, 255);

            // ── 가운데 큰 모니터 (받침대 위 + 뒤에 브라운관 몸통)
            Transform main = Group("Box_GroupMain", ox, Y(0.66f), 0f);
            PartM("Box_MainStand",   0f,  0f,    0.36f, 0.28f, h,         0.05f, dark, tStand, tStand, tStand, tStand, 0f, main);
            PartM("Box_MainScreen",  0f,  0f,    0.80f, 0.52f, h + 0.05f, 0.62f, dark, tMain, tCaseSide, tCaseSide, tCaseTop, 0f, main);
            PartM("Box_MainTube",    0f, -0.41f, 0.58f, 0.30f, h + 0.10f, 0.46f, dark, tTube, tTube, tTube, tTube, 0f, main);

            // ── 양옆 2단 모니터, 앉은 사람을 향해 비스듬히
            const float sideX = 0.80f;
            float sideY = Y(0.58f);
            float angle = sideMonitorAngle;
            if (sideMonitorsFaceSeat)
                angle = Mathf.Atan2(sideX, depthM + seatDistance - sideY) * Mathf.Rad2Deg;
            angle = Mathf.Clamp(angle, 0f, 45f);   // 너무 꺾이면 가운데 모니터랑 겹친다

            Transform left = Group("Box_GroupLeft", ox + sideX, sideY, angle);
            Monitor(left, "L_Low", h, tCam3, tCaseSide, tCaseTop, tTube, dark);
            Monitor(left, "L_High", h + 0.42f, tCam1, tCaseSide, tCaseTop, tTube, dark);
            Transform right = Group("Box_GroupRight", ox - sideX, sideY, -angle);
            Monitor(right, "R_Low", h, tCam4, tCaseSide, tCaseTop, tTube, dark);
            Monitor(right, "R_High", h + 0.42f, tCam2, tCaseSide, tCaseTop, tTube, dark);

            // ── 녹화기, 키보드, 클립보드, 서류
            PartM("Box_VCR",        X(0.82f, 0.26f), Y(1.08f), 0.46f, 0.32f, h,          0.11f,  dark,  tVcrFront, tVcrTop, tVcrTop, tVcrTop, 6f);
            PartM("Box_Keyboard",   ox,         Y(1.05f), 0.50f, 0.19f, h,          0.035f, dark,  tKeySide, tKeySide, tKeySide, tKeyTop, 2f);
            PartM("Box_Clipboard",  X(-0.50f, 0.20f), Y(1.08f), 0.34f, 0.26f, h,          0.014f, paper, tClipSide, tClipSide, tClipSide, tClipTop, -14f);
            PartM("Box_Paper1",     X(1.15f, 0.20f), Y(1.08f), 0.22f, 0.30f, h,          0.004f, paper, tPaper, tPaper, tPaper, tPaper, -15f);
            PartM("Box_Paper2",     X(1.06f, 0.20f), Y(1.16f), 0.22f, 0.30f, h + 0.004f, 0.004f, paper, tPaper, tPaper, tPaper, tPaper, 12f);

            // ── 머그컵, 스탠드는 기존 RaycastSprite2D 빌보드
            SpriteM("Box_Mug",  X(0.42f, 0.08f), Y(1.02f), h, 0.12f, tMug);
            SpriteM("Box_Lamp", X(-1.12f, 0.15f), Y(0.80f), h, 0.52f, tLamp);
        }

        // 옆 모니터 하나 = 화면 박스 + 뒤쪽 브라운관 몸통 (그룹 안 로컬 좌표)
        private void Monitor(Transform group, string id, float bottomM, Texture2D screen,
            Texture2D side, Texture2D top, Texture2D tube, Color32 color)
        {
            PartM($"Box_Mon{id}",  0f,  0f,    0.52f, 0.42f, bottomM,         0.42f, color, screen, side, side, top, 0f, group);
            PartM($"Box_Tube{id}", 0f, -0.33f, 0.38f, 0.24f, bottomM + 0.05f, 0.32f, color, tube, tube, tube, tube, 0f, group);
        }

        // 같이 돌아갈 부품들을 묶는 빈 오브젝트 (m 단위 위치, Z 회전)
        private Transform Group(string groupName, float xM, float yM, float rotationZ)
        {
            var go = new GameObject(groupName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(M(xM), M(yM), 0f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            return go.transform;
        }

        // m 단위로 받아서 월드 단위로 바꿔 박스를 만든다
        private void PartM(string partName, float xM, float yM, float wM, float lM, float bottomM, float hM, Color32 color,
            Texture2D frontTex, Texture2D backTex, Texture2D sideTex, Texture2D topTex, float rotationZ = 0f,
            Transform parent = null)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.localPosition = new Vector3(M(xM), M(yM), 0f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);

            var box = go.AddComponent<RaycastBox2D>();
            box.Configure(new Vector2(M(wM), M(lM)), M(bottomM), M(hM), color, frontTex, backTex, sideTex, topTex);
        }

        // 기존 RaycastSprite2D를 그대로 쓰고, 값만 인스펙터에 넣듯이 채운다.
        private void SpriteM(string partName, float xM, float yM, float bottomM, float hM, Texture2D image)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(M(xM), M(yM), 0f);
            go.transform.localRotation = Quaternion.identity;

            var sprite = go.AddComponent<RaycastSprite2D>();
#if UNITY_EDITOR
            var so = new SerializedObject(sprite);
            so.FindProperty("image").objectReferenceValue = image;
            so.FindProperty("height").floatValue = M(hM);
            so.FindProperty("elevation").floatValue = M(bottomM);
            so.ApplyModifiedPropertiesWithoutUndo();
            sprite.enabled = false;
            sprite.enabled = true;
#endif
        }

        // 위치·크기는 월드 단위(칸)
        private void Part(string partName, float cx, float cy, float w, float l, float bottom, float h, Color32 color,
            Texture2D frontTex, Texture2D backTex, Texture2D sideTex, Texture2D topTex)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(cx, cy, 0f);
            go.transform.localRotation = Quaternion.identity;

            var box = go.AddComponent<RaycastBox2D>();
            box.Configure(new Vector2(w, l), bottom, h, color, frontTex, backTex, sideTex, topTex);
        }

        private static Texture2D Load(Texture2D assigned, string fileName)
        {
            Texture2D tex = assigned != null ? assigned : Resources.Load<Texture2D>("RaycastDesk/" + fileName);
#if UNITY_EDITOR
            MakeReadable(tex);
#endif
            return tex;
        }

#if UNITY_EDITOR
        private static void MakeReadable(Texture2D tex)
        {
            if (tex == null) return;
            string path = AssetDatabase.GetAssetPath(tex);
            if (string.IsNullOrEmpty(path)) return;
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) return;

            bool dirty = !importer.isReadable || importer.filterMode != FilterMode.Point ||
                         importer.textureCompression != TextureImporterCompression.Uncompressed ||
                         importer.mipmapEnabled || importer.npotScale != TextureImporterNPOTScale.None;
            if (!dirty) return;

            importer.textureType = TextureImporterType.Default;
            importer.isReadable = true;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        private void OnDrawGizmosSelected()
        {
            // 벽선(뒷면) 표시
            Gizmos.color = Color.yellow;
            Vector3 r = transform.right * (widthCells * 0.5f);
            Gizmos.DrawLine(transform.position - r, transform.position + r);
        }
#endif
    }
}
