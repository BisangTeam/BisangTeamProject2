using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 아트 바이블의 팔레트. 이 게임에서 쓰는 색은 전부 여기서 꺼낸다.
    public static class HospitalPalette
    {
        public static readonly Color32 Void = new(14, 20, 18, 255);          // #0E1412 어둠
        public static readonly Color32 WardWall = new(94, 122, 116, 255);    // #5E7A74 병동 벽
        public static readonly Color32 WardWallDark = new(60, 82, 77, 255);  // #3C524D
        public static readonly Color32 Tile = new(184, 174, 148, 255);       // #B8AE94 누런 타일
        public static readonly Color32 TileDark = new(138, 128, 104, 255);   // #8A8068
        public static readonly Color32 Metal = new(107, 114, 118, 255);      // #6B7276 금속
        public static readonly Color32 MetalDark = new(66, 72, 76, 255);     // #42484C
        public static readonly Color32 Paper = new(217, 211, 191, 255);      // #D9D3BF 종이
        public static readonly Color32 Ink = new(58, 58, 54, 255);           // #3A3A36
        public static readonly Color32 Blood = new(142, 18, 24, 255);        // #8E1218 피 (강조)
        public static readonly Color32 BloodBright = new(192, 36, 42, 255);  // #C0242A
        public static readonly Color32 Amber = new(217, 164, 65, 255);       // #D9A441 설비 표시등
        public static readonly Color32 Monitor = new(111, 211, 154, 255);    // #6FD39A 모니터 녹색
        public static readonly Color32 BrainLink = new(127, 178, 255, 255);  // #7FB2FF 뇌 밑줄
        public static readonly Color32 Rust = new(122, 74, 46, 255);         // #7A4A2E 녹
        public static readonly Color32 Mint = new(169, 194, 180, 255);       // #A9C2B4 병상 커튼

        public static string Hex(Color32 c) => ColorUtility.ToHtmlStringRGB(c);
        public static Color WithAlpha(Color32 c, float a) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, a);
    }
}
