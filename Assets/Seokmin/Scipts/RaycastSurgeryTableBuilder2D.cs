using Hyunwoo._Scripts.RenderObjects;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Hyunwoo.Raycasting2D.Scripts
{
    public class RaycastSurgeryTableBuilder2D : MonoBehaviour
    {
        [Tooltip("벽 높이 1이 실제로 몇 m인지")]
        [SerializeField, Min(0.5f)] private float metersPerUnit = 2.7f;

        [Header("텍스처 (비우면 Resources/RaycastSurgery/에서 자동으로 찾음)")]
        [SerializeField] private Texture2D baseTex;        
        [SerializeField] private Texture2D column;        
        [SerializeField] private Texture2D frameSide;      
        [SerializeField] private Texture2D frameEnd;       
        [SerializeField] private Texture2D padSide;        
        [SerializeField] private Texture2D padTop;         
        [SerializeField] private Texture2D padSmall;      
        [SerializeField] private Texture2D steel;        
        [SerializeField] private Texture2D lampArm;   
        [SerializeField] private Texture2D lampSprite; 

        [Header("텍스처 없을 때 색")]
        [SerializeField] private Color32 steelColor = new Color32(150, 156, 160, 255);
        [SerializeField] private Color32 darkSteelColor = new Color32(84, 88, 94, 255);
        [SerializeField] private Color32 padColor = new Color32(46, 58, 74, 255);

        [Header("옵션")]
        [Tooltip("천장에 매달린 무영등도 만든다")]
        [SerializeField] private bool addLamp = true;
        [Tooltip("루트에 BoxCollider2D를 수술대 크기로 붙인다. 레이어는 wallMask에 없는 걸로!")]
        [SerializeField] private bool addCollider = true;

        [ContextMenu("수술대 박스 만들기")]
        public void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (!child.name.StartsWith("Box_")) continue;
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }

            Texture2D tBase = Load(baseTex, "st_base");
            Texture2D tColumn = Load(column, "st_column");
            Texture2D tFrameSide = Load(frameSide, "st_frame_side");
            Texture2D tFrameEnd = Load(frameEnd, "st_frame_end");
            Texture2D tPadSide = Load(padSide, "st_pad_side");
            Texture2D tPadTop = Load(padTop, "st_pad_top");
            Texture2D tPadSmall = Load(padSmall, "st_pad_small");
            Texture2D tSteel = Load(steel, "st_steel");
            Texture2D tLampArm = Load(lampArm, "st_lamp_arm");
            Texture2D tLampSprite = Load(lampSprite, "st_lamp_sprite");

            Part("Box_Base",        0f,     0f,    0.55f, 0.90f, 0f,    0.08f, darkSteelColor,
                tBase, tBase, tBase, tSteel);
            Part("Box_Column",      0f,     0f,    0.30f, 0.42f, 0.08f, 0.62f, steelColor,
                tColumn, tColumn, tColumn, tSteel);
            Part("Box_Frame",       0f,     0f,    0.52f, 1.90f, 0.70f, 0.06f, steelColor,
                tFrameEnd, tFrameEnd, tFrameSide, tSteel);
            Part("Box_Pad",         0f,     0f,    0.50f, 1.86f, 0.76f, 0.08f, padColor,
                tPadSmall, tPadSmall, tPadSide, tPadTop);
            Part("Box_HeadFrame",   0f,    -1.07f, 0.26f, 0.24f, 0.72f, 0.04f, steelColor,
                tSteel, tSteel, tSteel, tSteel);
            Part("Box_Headrest",    0f,    -1.07f, 0.26f, 0.22f, 0.76f, 0.07f, padColor,
                tPadSmall, tPadSmall, tPadSmall, tPadSmall);
            Part("Box_ArmL",       -0.42f, -0.42f, 0.32f, 0.14f, 0.78f, 0.04f, padColor,
                tPadSmall, tPadSmall, tPadSmall, tPadSmall);
            Part("Box_ArmR",        0.42f, -0.42f, 0.32f, 0.14f, 0.78f, 0.04f, padColor,
                tPadSmall, tPadSmall, tPadSmall, tPadSmall);

            if (addLamp)
            {
                const float lampBottom = 1.72f, lampHeight = 0.32f;  
                float armBottom = lampBottom + lampHeight - 0.04f;
                float armHeight = Mathf.Max(0.05f, metersPerUnit - armBottom);  

                Part("Box_LampArm", 0f, -0.10f, 0.06f, 0.06f, armBottom, armHeight, steelColor,
                    tLampArm, tLampArm, tLampArm, tLampArm);
                LampSprite("Box_LampHead", 0f, -0.10f, lampBottom, lampHeight, tLampSprite);
            }

            if (addCollider)
            {
                var col = GetComponent<BoxCollider2D>();
                if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
                col.offset = Vector2.zero;
                col.size = new Vector2(0.6f, 2.0f) / metersPerUnit;
            }
        }

        private void Part(string partName, float cx, float cy, float w, float l, float bottom, float h, Color32 color,
            Texture2D front, Texture2D back, Texture2D side, Texture2D top)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(cx / metersPerUnit, cy / metersPerUnit, 0f);
            go.transform.localRotation = Quaternion.identity;

            var box = go.AddComponent<RaycastBox2D>();
            box.Configure(new Vector2(w, l) / metersPerUnit, bottom / metersPerUnit, h / metersPerUnit, color,
                front, back, side, top);
        }

        private void LampSprite(string partName, float cx, float cy, float bottom, float h, Texture2D image)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(cx / metersPerUnit, cy / metersPerUnit, 0f);
            go.transform.localRotation = Quaternion.identity;

            var sprite = go.AddComponent<RaycastSprite2D>();
#if UNITY_EDITOR
            var so = new SerializedObject(sprite);
            so.FindProperty("image").objectReferenceValue = image;
            so.FindProperty("height").floatValue = h / metersPerUnit;
            so.FindProperty("elevation").floatValue = bottom / metersPerUnit;
            so.ApplyModifiedPropertiesWithoutUndo();
            sprite.enabled = false;
            sprite.enabled = true;
#else
            Debug.LogWarning("무영등 스프라이트 값은 에디터에서 만들 때만 자동으로 채워져. 플레이 빌드에서는 인스펙터에서 직접 넣어줘.", sprite);
#endif
        }

        private static Texture2D Load(Texture2D assigned, string fileName)
        {
            Texture2D tex = assigned != null ? assigned : Resources.Load<Texture2D>("RaycastSurgery/" + fileName);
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
#endif
    }
}
