using System.Collections.Generic;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 2구역 문(29,-8)과 그 너머 환자 이송 통로 (x 30~33, y -10~-6). 2구역(중앙진료부)의 입구다.
    //  · 2구역 문은 복도 쪽 벽의 숫자판에 번호를 넣으면 열린다. 번호는 배선실 위 덕트 막다른 곳의 쪽지(H_21)에 있다.
    //  · 통로는 덕트의 철창(29,-7)으로 먼저 내다볼 수 있다. 안쪽 벽에 "중앙진료부" 판과 문이 보인다.
    //  · 안쪽 문(34,-8)은 검사 대기실로 열린다 (IntroBuilder.Zone2.cs).
    //  · 07은 1구역에 있는 동안 1구역 밖(x 30~)으로 나오지 않는다 (HospitalFlow.zone1Area).
    //    2구역 관제실에 들어서면 WakeZone2로 2구역에서 다시 깨어난다 (zone2Area).
    public static partial class IntroBuilder
    {
        private static void BuildLabAnte(Ctx c)
        {
            Texture2D dark = PropTex("metal_dark");

            // ── 복도 쪽 숫자판: 2구역 문 바로 남쪽 벽 (28,-7), 문 쪽으로 붙여서 ──
            Transform pad = Group(c, "Zone2 Keypad (2구역 문 숫자판)", 28.74f, -7.02f, FaceN);
            RaycastBox2D face = Box(pad, "Keypad Face", 0f, 0f, 0.22f, 0.06f, 1.05f, 0.3f, DarkC, T("access_locked"), dark, dark, dark);
            GameObject glow = Lamp(c.Lights, 28.74f, -7.25f, 0.2f, 0.7f, false, false, name: "Zone2 Keypad Glow");
            glow.SetActive(false);
            var screen = pad.gameObject.AddComponent<ConsoleScreen>();
            S(screen, "screen", face);
            SArray(screen, "states", new List<Object> { T("access_locked"), T("access_open") });
            S(screen, "glow", glow.GetComponent<RaycastLight2D>());

            GameObject padGo = Go("Use · 2구역 문 숫자판", c.Triggers, P(28.74f, -7.3f));
            var spot = padGo.AddComponent<NumberPadSpot>();
            S(spot, "prompt", "번호 입력");
            S(spot, "reach", 1.0f);
            S(spot, "code", Zone2DoorCode);
            S(spot, "title", "2구역 문 번호");
            S(spot, "solvedFlag", "zone2_door_unlocked");
            OnUseInt(spot, "onSolved", screen.Show, 1);
            if (c.Gates.TryGetValue(DoorZone2Ward, out StoryGate zone2)) OnUseBool(spot, "onSolved", zone2.Unlock, true);
            else Report.AppendLine("환자 이송 통로: 2구역 문(" + DoorZone2Ward + ")을 못 찾아 숫자판을 잇지 못했다.");

            // ── 환자 이송 통로 ──
            // 안쪽 벽(x 34): 검사 대기실 문(34,-8), 문 옆에 이름판, 붉은 경광등, 생물 위험 표지
            DoorSign(c, "sign_exam_wing", 34, -9, 'W', 0.3f);
            // 서쪽 벽 철창(29,-7)에서 똑바로 보이는 자리에 큰 글씨 이름판. 덕트에서 2구역 입구를 알아보는 표지다.
            DecorFit(c, T("sign_exam_wing_big"), 34, -7, 'W', 0.06f, 0.44f, 0.3f, "Sign 중앙진료부 (큰 글씨, 철창에서 보임)");
            Decor(c, T("siren_red"), 34, -7, 'W', -0.28f, 0.84f, 0.12f, 0.08f, null, "Siren (경광등, 꺼짐)");
            Decor(c, SeonhoArt("biohazard"), 34, -6, 'W', 0f, 0.4f, 0.28f, 0.28f, null, "Biohazard (생물 위험)");
            WallPoster(c, "notice_transfer", 31, -11, 'S');
            WallPoster(c, "poster_ppe", 33, -11, 'S', 0.34f, 0.48f);

            // 묶는 띠가 달린 이송 침대, 그 옆 수액 걸이. 침대에서 안쪽 문까지 끌린 핏자국.
            F(c, RaycastPropKind.Gurney, 31.55f, -9.35f, FaceE, "Gurney (보호대 달린 이송 침대)");
            Prop(c, RaycastPropKind.IVStand, 30.55f, -9.6f, 0f, "IV Stand (환자 이송 통로)");
            F(c, RaycastPropKind.Shelf, 33.45f, -9.81f, FaceS, "Reagent Shelf (시약 선반)", T("shelf_reagents"));
            Prop(c, RaycastPropKind.BodyBag, 32.7f, -6.45f, FaceE, "Body Bag (시신 가방)");
            FloorDecal(c, T("blood_drag"), 32.3f, -8.1f, FaceE, 0.42f, 2.6f);
            FloorDecal(c, T("blood_pool"), 33.55f, -7.6f, 0f, 0.6f, 0.5f);
            FloorDecal(c, T("blood_drops"), 30.7f, -7.4f, 30f, 0.4f, 0.4f);

            // 꺼질 듯 깜박이는 전등 하나. 철창 너머로 들여다볼 때 이 빛에 방이 드러난다.
            // 문 틈 빛은 깜박이지 않아서, 전등이 꺼진 사이에도 안쪽 문과 이름판은 희미하게 보인다.
            Lamp(c.Lights, 32.3f, -7.4f, 0.5f, 3.0f, true, speed: 7f, name: "Transfer Passage Lamp (깜박임)");
            Lamp(c.Lights, 33.45f, -7.2f, 0.3f, 1.6f, false, false, name: "Exam Door Glow (검사 대기실 문 틈)");
        }
    }
}
