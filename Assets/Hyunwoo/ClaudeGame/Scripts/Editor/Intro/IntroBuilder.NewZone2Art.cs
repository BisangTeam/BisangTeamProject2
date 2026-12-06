using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // JUN 씬 2구역(ZonePlan)의 문표와 기록물.
    // 문표: PhotoSurface(사진 결을 다시 칠한 판) 위에 글자를 쓰고 Relief로 턱을 준다. 외곽선·넓은 단색 면 없이 (AGENTS.md "실사 로우폴리").
    // 기록물: 사람이 쓴 평서문 "~했다 / ~있다". 개조식 "~함, ~음"은 쓰지 않는다. 제목을 본문 첫 줄에 되풀이하지 않는다.
    public static partial class IntroBuilder
    {
        // 방 이름 → (문표 그림 이름, 문표 글자). 글자가 방 이름과 다른 것: 엘리베이터 전실은 "제한구역"으로 붙인다.
        private static readonly Dictionary<string, (string tex, string text)> Z2SignText = new()
        {
            ["X선 촬영실"] = ("z2n_sign_xray", "X선 촬영실"), ["CT 검사실"] = ("z2n_sign_ct", "CT 검사실"),
            ["초음파실"] = ("z2n_sign_us", "초음파실"), ["내시경실"] = ("z2n_sign_endo", "내시경실"),
            ["심전도실"] = ("z2n_sign_ecg", "심전도실"), ["채혈실"] = ("z2n_sign_blood", "채혈실"),
            ["검사 복도"] = ("z2n_sign_exam_corr", "검사 복도"), ["검사 대기실"] = ("z2n_sign_exam_wait", "검사 대기실"),
            ["환자 이송 통로"] = ("z2n_sign_patient_way", "환자 이송 통로"), ["환자 탈의실"] = ("z2n_sign_patient_dress", "환자 탈의실"),
            ["회복실"] = ("z2n_sign_recovery", "회복실"), ["약품 준비실"] = ("z2n_sign_pharm", "약품 준비실"),
            ["환자 이송 복도"] = ("z2n_sign_transfer_corr", "환자 이송 복도"), ["이송 대기실"] = ("z2n_sign_transfer_wait", "이송 대기실"),
            ["격리실 앞 복도"] = ("z2n_sign_iso_corr", "격리실 앞 복도"),
            ["수술 준비실"] = ("z2n_sign_preop", "수술 준비실"), ["수술실"] = ("z2n_sign_or", "수술실"),
            ["격리 처치실"] = ("z2n_sign_iso", "격리 처치실"), ["제어실"] = ("z2n_sign_control", "제어실"),
            ["이송 통로"] = ("z2n_sign_transfer_way", "이송 통로"), ["이송 장비실"] = ("z2n_sign_equip", "이송 장비실"),
            ["직원 통로"] = ("z2n_sign_staff_way", "직원 통로"), ["중앙 통로"] = ("z2n_sign_central", "중앙 통로"),
            ["의료진 탈의실"] = ("z2n_sign_staff_dress", "의료진 탈의실"), ["의료진 복도"] = ("z2n_sign_staff_corr", "의료진 복도"),
            ["책임자 사무실"] = ("z2n_sign_chief", "책임자 사무실"), ["청소 도구실"] = ("z2n_sign_janitor", "청소 도구실"),
            ["엘리베이터 홀"] = ("z2n_sign_elev_hall", "엘리베이터 홀"), ["엘리베이터 전실"] = ("z2n_sign_restricted", "제한구역"),
            ["전용 엘리베이터"] = ("z2n_sign_lift", "전용 엘리베이터")
        };

        // 구역별 문표 색 띠 (검사 파랑, 수술 초록, 직원 회색, 제한 빨강 따위)
        private static Color32 Z2Stripe(IntroZone zone) => zone switch
        {
            IntroZone.Exam or IntroZone.Clinic => Rgb(52, 92, 132),
            IntroZone.Surgery => Rgb(54, 112, 92),
            IntroZone.Care => Rgb(96, 128, 112),
            IntroZone.Control or IntroZone.Restricted => Rgb(140, 46, 40),
            IntroZone.Office or IntroZone.Staff => Rgb(104, 100, 92),
            _ => Rgb(120, 106, 70)
        };

        private static void Z2Art()
        {
            int seed = 9100;
            foreach (var (room, (tex, text)) in Z2SignText)
            {
                IntroZone zone = Z2Zones.TryGetValue(room, out IntroZone z) ? z : IntroZone.Clinic;
                Z2Plate(tex, text, Rgb(206, 204, 194), Rgb(46, 50, 54), Z2Stripe(zone), seed++);
            }
            // 방향·경고 표지
            Z2Plate("z2n_sign_to_lift_r", "전용 엘리베이터 →", Rgb(200, 198, 186), Rgb(44, 48, 52), Rgb(140, 46, 40), seed++);
            Z2Plate("z2n_sign_to_lift_l", "← 전용 엘리베이터", Rgb(200, 198, 186), Rgb(44, 48, 52), Rgb(140, 46, 40), seed++);
            Z2Plate("z2n_sign_staff_only", "관계자 외 출입 금지", Rgb(196, 190, 176), Rgb(120, 40, 34), Rgb(140, 46, 40), seed++);
            Z2Plate("z2n_sign_iso_warn", "격리 중 · 문 열지 말 것", Rgb(196, 186, 150), Rgb(110, 36, 30), Rgb(150, 120, 40), seed++);
            Z2Plate("z2n_sign_switch", "제한구역 해제 · 승강기 호출", Rgb(58, 60, 58), Rgb(206, 200, 176), Rgb(150, 120, 40), seed++);
        }

        // 사진 결 판 위에 쓴 문표 한 장 (높이 21px, 폭은 글자에 맞춘다. 40px보다 좁게 만들지 않는다).
        private static void Z2Plate(string name, string text, Color32 plate, Color32 ink, Color32 stripe, int seed)
        {
            int tw = HangulText.Width(text);
            int w = Mathf.Max(44, tw + 17), h = 21;
            PixelCanvas p = PhotoSurface(w, h, Mat.Plastic, plate, seed, 0.5f, 0.25f);
            PhotoRect(p, 0, 0, 4, h, Mat.Paint, stripe, seed + 7, 0.7f);
            ShadeRect(p, 4, 0, 1, h, 0.82f);
            HangulText.Draw(p, 10, 5, text, ink, 1f, 1);
            Relief(p, 0, 0, w, h, false, 0.12f);
            GrimeUp(p, 0.2f, 0.4f);
            // 나사 두 개
            p.Blend(2, h - 3, Rgb(150, 150, 146), 0.8f);
            p.Blend(w - 3, h - 3, Rgb(150, 150, 146), 0.8f);
            Soften(p, 0.15f);
            SaveRaw(p, name);
        }

        #region 기록물

        private sealed class Z2RecordSet
        {
            public RecordLinkSO ExamDesk, Recovery, DrugLog, Transfer, Lift, Control, Equipment, Surgery;
            public readonly List<RecordLinkSO> All = new();
        }

        private static Z2RecordSet Z2BuildRecords()
        {
            var r = new Z2RecordSet();
            r.ExamDesk = Z2Rec(r, "Z2N_01_ExamDesk", "검사 접수 메모", "cover_sticky",
@"특수 검사 대상은 접수 번호만 적고 이름 칸은 비운다. 보호자가 찾아와 물어도 검사 중이라고만 한다.

오늘 들어온 번호는 0412, 0415, 0419다. 셋 다 채혈과 심전도를 먼저 하고 CT로 넘겼다. 결과지는 접수대에 두지 않고 책임자 사무실로 바로 올린다.

0419는 채혈실에서 바늘을 세 번 바꿨다. 피가 굳지 않는다고 했다. 검사 복도 끝 문은 닫아 두었다.");

            r.Recovery = Z2Rec(r, "Z2N_02_Recovery", "회복실 인계장", "cover_letter",
@"2번 침대는 마취에서 깬 뒤로 맥이 두 번씩 뛴다. 모니터가 고장 난 줄 알고 바꿨는데 새 모니터도 같은 모양을 그렸다.

수술 준비실 쪽 문은 어제부터 걸쇠를 걸어 두었다. 그쪽으로는 아무도 들이지 말라는 지시가 내려왔다. 물품은 약품 준비실을 거쳐 들여온다.

밤에 벽 아래 환기구에서 긁는 소리가 나도 들여다보지 않는다. 환기구가 수술 준비실과 이어져 있어서 그쪽 소리가 넘어온다.");

            r.DrugLog = Z2Rec(r, "Z2N_03_DrugLog", "약품 반출 기록", "cover_dotmatrix",
@"날짜     약품          수량    받은 곳
11/21   진정제 주사    20     격리 처치실
11/22   진정제 주사    40     격리 처치실
11/24   진정제 주사    40     격리 처치실 (서명 없음)
11/25   항응고제       12     제어실

진정제가 이틀 만에 두 배로 나갔다. 격리 처치실에서는 빈 앰플을 돌려주지 않는다.
제어실 몫은 문으로 넣을 수가 없어서 벽 아래 환기구 안에 밀어 넣어 두었다. 저쪽에서 가져간다고 했다.");

            r.Transfer = Z2Rec(r, "Z2N_04_Transfer", "지하 연구시설 이송 지침", "cover_cream",
@"특수 검사를 마친 대상은 이 층에 오래 두지 않는다. 결과가 나오면 격리 처치실로 옮겨 진정시킨 뒤 전용 엘리베이터로 지하 연구시설(B2)에 내려보낸다.

이송은 이송 대기실에서 시작한다. 침상째 이송 통로를 지나 엘리베이터 홀로 가고, 제한구역 문은 제어실에서 열어 준다. 이송팀 말고는 아무도 따라 내려가지 않는다.

최근 두 번은 진정이 듣지 않아 격리 처치실 문을 잠근 채로 두었다. 그 상태로는 옮길 수 없다. 지하에서 사람을 올려 보내기로 했다.");

            r.Lift = Z2Rec(r, "Z2N_05_Lift", "전용 엘리베이터 운영", "cover_tape",
@"전용 엘리베이터는 B2와 이 층만 오간다. 평소에는 지하에 서 있고, 부를 때만 올라온다.

부르는 곳은 제어실 한 곳이다. 제어실 책상의 스위치를 올리면 제한구역 문이 풀리고 엘리베이터가 올라오기 시작한다. 두 층을 올라오는 데 30초쯤 걸린다.

이 스위치는 격리 처치실 잠금과 같은 회로에 물려 있다. 시공사가 그렇게 해 두었다. 스위치를 올리면 격리 처치실 문도 같이 풀린다. 이송할 때는 그편이 편했다. 지금은 그 안에 무엇이 있는지 먼저 생각해야 한다.");

            r.Control = Z2Rec(r, "Z2N_06_Control", "제어실 출입", "cover_letter",
@"제어실 문은 지난주에 안쪽에서 무언가 넘어지면서 막혔다. 바깥에서는 열 수 없다. 남쪽 벽은 고정 철창이라 복도에서 안이 들여다보일 뿐이다.

시설팀이 올 때까지는 약품 준비실 벽 아래 환기구로 드나든다. 덮개 나사는 풀어 두었다. 덕트가 짧아서 조금만 기어가면 제어실 쪽 덮개가 나온다.

들어갈 때는 격리실 앞 복도에 아무도 없는지 먼저 본다. 철창 너머로 제어실이 보이는 만큼 저쪽에서도 제어실이 보인다.");

            r.Equipment = Z2Rec(r, "Z2N_07_Equipment", "이송 장비 점검표", "cover_grid",
@"보호대 달린 이송 침대 네 대 가운데 두 대는 잠금 고리가 휘었다. 끈으로 묶어 쓰는 수밖에 없다.

산소통은 세 개가 남았다. 하나는 밸브가 새서 따로 세워 두었다.

책임자 사무실과 이 방 사이 천장 덕트로 바람이 샌다. 이송 통로 천장 철망 위로 지나가는 길이다. 사무실 쪽 환기구 덮개가 헐겁다고 시설팀에 적어 보냈다.");

            r.Surgery = Z2Rec(r, "Z2N_08_Surgery", "수술실 메모", "cover_torn",
@"이 방에서 한 처치는 수술 기록으로 남기지 말라는 지시가 있었다. 그래서 이 종이는 기록이 아니라 내 메모다.

0412. 가슴을 열기도 전에 출혈이 멈췄다. 상처가 닫히는 속도가 우리가 꿰매는 속도보다 빨랐다. 과장은 검체만 떼어 내고 덮으라고 했다.

처치가 끝난 뒤 대상은 격리 처치실로 옮겼다. 직원 통로로 나갈 때 대상의 눈이 떠 있었다.");

            r.Lift.links.Add(Link("제어실 책상의 스위치", "제어실 남쪽 철창 앞 낮은 책상에 있다. 제한구역 문과 엘리베이터 호출, 격리 처치실 잠금이 한 회로다."));
            r.Control.links.Add(Link("약품 준비실 벽 아래 환기구", "약품 준비실 동쪽 벽 아래 덮개다. 짧은 덕트 너머가 제어실이다."));
            r.Equipment.links.Add(Link("천장 덕트", "책임자 사무실 동쪽 벽 환기구와 이송 장비실 서쪽 벽 환기구를 잇는다. 이송 통로 위를 지난다."));
            r.Recovery.links.Add(Link("벽 아래 환기구", "회복실 남쪽 벽 아래 환기구다. 벽 속 덕트가 수술 준비실과 내시경실로 갈라진다."));
            foreach (RecordLinkSO record in new[] { r.Lift, r.Control, r.Equipment, r.Recovery })
            {
                EditorUtility.SetDirty(record);
                AssetDatabase.SaveAssetIfDirty(record);
            }
            return r;
        }

        // 2구역 기록물은 이 빌더가 관리한다. 다시 지을 때마다 글을 새로 넣는다 (팀이 고칠 일이 생기면 이 파일을 고친다).
        private static RecordLinkSO Z2Rec(Z2RecordSet set, string file, string theme, string cover, string writing)
        {
            string path = Root + "Records/" + file + ".asset";
            var record = AssetDatabase.LoadAssetAtPath<RecordLinkSO>(path);
            if (record == null)
            {
                record = ScriptableObject.CreateInstance<RecordLinkSO>();
                AssetDatabase.CreateAsset(record, path);
            }
            var so = new SerializedObject(record);
            so.FindProperty("<Theme>k__BackingField").stringValue = theme;
            so.FindProperty("<Writing>k__BackingField").stringValue = writing.Replace("\r\n", "\n");
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CoverDir + cover + ".png");
            if (sprite == null) Report.AppendLine("문서 표지 없음: " + cover);
            so.FindProperty("<Paper>k__BackingField").objectReferenceValue = sprite;
            so.FindProperty("<Image>k__BackingField").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            record.links.Clear();
            EditorUtility.SetDirty(record);
            AssetDatabase.SaveAssetIfDirty(record);
            set.All.Add(record);
            return record;
        }

        #endregion
    }
}
