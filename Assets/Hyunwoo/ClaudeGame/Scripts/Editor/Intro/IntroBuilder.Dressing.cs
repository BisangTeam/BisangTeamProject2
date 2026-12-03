using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 방을 꾸밀 때 같이 쓰는 벽 장식 도우미: 복도 포스터, 손잡이, 꺼진 TV.
    public static partial class IntroBuilder
    {
        // 복도 벽 포스터: 손잡이 위 높이(바닥에서 약 1m)에 붙인다
        private static void WallPoster(Ctx c, string tex, int wx, int wy, char face, float height = 0.38f, float elevation = 0.46f) =>
            DecorFit(c, T(tex), wx, wy, face, 0f, elevation, height, "Poster " + tex);

        // 병동 복도 벽 손잡이 (바닥에서 0.8m)
        private static void Handrails(Ctx c, char face, params Vector2Int[] cells)
        {
            foreach (Vector2Int w in cells) Decor(c, T("handrail"), w.x, w.y, face, 0f, 0.38f, 1.0f, 0.035f, null, "Handrail (손잡이)");
        }

        private static void Tv(Ctx c, int wx, int wy, char face) => Decor(c, T("tv_off"), wx, wy, face, 0f, 0.62f, 0.36f, 0.225f, null, "TV (꺼짐)");
    }
}
