using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Hyunwoo.Raycasting2D.Scripts
{
    // 요즘 병원 전동 침대 모양을 박스 13개로 만든다.
    // 빈 GameObject에 붙이고 인스펙터 ⋮ 메뉴 → "침대 박스 만들기".
    // 머리 쪽 = -up, 발 쪽 = +up. 오브젝트를 돌리면 침대도 같이 돈다.
    //
    // 텍스처: 칸을 비워두면 Assets/Resources/RaycastBed/ 폴더에서 같은 이름의 PNG를 자동으로 찾는다.
    //         에디터에서 만들 때 Read/Write, Point 필터, 압축 없음도 자동으로 맞춰 준다.
    public class RaycastBedBuilder2D : MonoBehaviour
    {
        [Tooltip("벽 높이 1이 실제로 몇 m인지 (침대 크기를 m로 적어두고 이걸로 나눈다)")]
        [SerializeField, Min(0.5f)] private float metersPerUnit = 2.7f;

        [Header("텍스처 (비우면 Resources/RaycastBed/에서 자동으로 찾음)")]
        [SerializeField] private Texture2D underSide;      // bed_under_side   하부 프레임 옆면 (기둥·바퀴, 나머지 투명)
        [SerializeField] private Texture2D underEnd;       // bed_under_end    하부 프레임 앞뒤
        [SerializeField] private Texture2D deckSide;       // bed_deck_side    매트리스 받침 옆면 (흰색 + 연두 줄)
        [SerializeField] private Texture2D deckEnd;        // bed_deck_end
        [SerializeField] private Texture2D mattressSide;   // bed_mattress_side
        [SerializeField] private Texture2D mattressTop;    // bed_mattress_top
        [SerializeField] private Texture2D blanket;        // bed_blanket
        [SerializeField] private Texture2D pillow;         // bed_pillow
        [SerializeField] private Texture2D headboard;      // bed_headboard    손잡이 구멍은 투명
        [SerializeField] private Texture2D footboard;      // bed_footboard
        [SerializeField] private Texture2D railHead;       // bed_rail_head    난간 구멍은 투명
        [SerializeField] private Texture2D railFoot;       // bed_rail_foot
        [SerializeField] private Texture2D white;          // bed_white        판 두께면·윗면

        [Header("텍스처 없을 때 색")]
        [SerializeField] private Color32 whiteColor = new Color32(222, 222, 214, 255);
        [SerializeField] private Color32 frameColor = new Color32(128, 132, 136, 255);
        [SerializeField] private Color32 mattressColor = new Color32(150, 180, 214, 255);
        [SerializeField] private Color32 blanketColor = new Color32(118, 152, 204, 255);
        [SerializeField] private Color32 pillowColor = new Color32(140, 176, 214, 255);

        [Header("충돌")]
        [Tooltip("루트에 BoxCollider2D를 침대 크기로 붙인다. 레이어는 wallMask에 없는 걸로!")]
        [SerializeField] private bool addCollider = true;

        [ContextMenu("침대 박스 만들기")]
        public void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (!child.name.StartsWith("Box_")) continue;
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }

            Texture2D tUnderSide = Load(underSide, "bed_under_side");
            Texture2D tUnderEnd = Load(underEnd, "bed_under_end");
            Texture2D tDeckSide = Load(deckSide, "bed_deck_side");
            Texture2D tDeckEnd = Load(deckEnd, "bed_deck_end");
            Texture2D tMatSide = Load(mattressSide, "bed_mattress_side");
            Texture2D tMatTop = Load(mattressTop, "bed_mattress_top");
            Texture2D tBlanket = Load(blanket, "bed_blanket");
            Texture2D tPillow = Load(pillow, "bed_pillow");
            Texture2D tHead = Load(headboard, "bed_headboard");
            Texture2D tFoot = Load(footboard, "bed_footboard");
            Texture2D tRailHead = Load(railHead, "bed_rail_head");
            Texture2D tRailFoot = Load(railFoot, "bed_rail_foot");
            Texture2D tWhite = Load(white, "bed_white");

            // 단위: m (x = 폭 방향 위치, y = 길이 방향 위치, 머리 쪽이 -)
            //   이름              중심x    중심y   폭     길이   바닥   높이   색
            // 하부 프레임 (리프트 기둥 + 바퀴, 사이가 뚫려 있음)
            Part("Box_Under",       0f,      0f,    0.80f, 1.90f, 0f,    0.35f, frameColor,
                tUnderEnd, tUnderEnd, tUnderSide, null, drawTop: false);
            // 매트리스 받침 (흰색 + 연두 줄)
            Part("Box_Deck",        0f,      0f,    0.92f, 2.00f, 0.35f, 0.12f, whiteColor,
                tDeckEnd, tDeckEnd, tDeckSide, tWhite);
            // 매트리스
            Part("Box_Mattress",    0f,      0f,    0.86f, 1.90f, 0.47f, 0.14f, mattressColor,
                tMatSide, tMatSide, tMatSide, tMatTop);
            // 구겨진 이불
            Part("Box_Blanket",     0f,      0.28f, 0.84f, 1.05f, 0.61f, 0.07f, blanketColor,
                tBlanket, tBlanket, tBlanket, tBlanket);
            // 베개
            Part("Box_Pillow",      0f,     -0.70f, 0.60f, 0.32f, 0.61f, 0.12f, pillowColor,
                tPillow, tPillow, tPillow, tPillow);
            // 머리판 / 발판 (흰 플라스틱, 손잡이 구멍)
            Part("Box_Headboard",   0f,     -1.03f, 0.96f, 0.06f, 0.20f, 0.78f, whiteColor,
                tHead, tHead, tWhite, tWhite);
            Part("Box_Footboard",   0f,      1.03f, 0.96f, 0.06f, 0.20f, 0.62f, whiteColor,
                tFoot, tFoot, tWhite, tWhite);
            // 난간 4개 (머리 쪽 2, 발 쪽 2)
            Part("Box_RailHeadL",  -0.475f, -0.55f, 0.03f, 0.72f, 0.58f, 0.36f, whiteColor,
                tWhite, tWhite, tRailHead, tWhite);
            Part("Box_RailHeadR",   0.475f, -0.55f, 0.03f, 0.72f, 0.58f, 0.36f, whiteColor,
                tWhite, tWhite, tRailHead, tWhite);
            Part("Box_RailFootL",  -0.475f,  0.38f, 0.03f, 0.82f, 0.58f, 0.30f, whiteColor,
                tWhite, tWhite, tRailFoot, tWhite);
            Part("Box_RailFootR",   0.475f,  0.38f, 0.03f, 0.82f, 0.58f, 0.30f, whiteColor,
                tWhite, tWhite, tRailFoot, tWhite);

            if (addCollider)
            {
                var col = GetComponent<BoxCollider2D>();
                if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
                col.offset = Vector2.zero;
                col.size = new Vector2(1.0f, 2.12f) / metersPerUnit;
            }
        }

        private void Part(string partName, float cx, float cy, float w, float l, float bottom, float h, Color32 color,
            Texture2D front, Texture2D back, Texture2D side, Texture2D top, bool drawTop = true)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(cx / metersPerUnit, cy / metersPerUnit, 0f);
            go.transform.localRotation = Quaternion.identity;

            var box = go.AddComponent<RaycastBox2D>();
            box.Configure(new Vector2(w, l) / metersPerUnit, bottom / metersPerUnit, h / metersPerUnit, color,
                front, back, side, top, drawTop);
        }

        private static Texture2D Load(Texture2D assigned, string fileName)
        {
            Texture2D tex = assigned != null ? assigned : Resources.Load<Texture2D>("RaycastBed/" + fileName);
#if UNITY_EDITOR
            MakeReadable(tex);
#endif
            return tex;
        }

#if UNITY_EDITOR
        // 레이캐스터가 픽셀을 직접 읽으니까 Read/Write를 켜고, 도트 느낌이 나게 Point 필터·무압축으로 맞춘다.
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
#endif
    }
}
