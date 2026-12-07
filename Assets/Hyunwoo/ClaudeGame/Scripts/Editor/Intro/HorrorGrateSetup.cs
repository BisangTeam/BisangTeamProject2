using System;
using System.Linq;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEditor;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    public static class HorrorGrateSetup
    {
        public static string Build(Transform root)
        {
            var sceneRoots = root.gameObject.scene.GetRootGameObjects();
            var flow = sceneRoots.SelectMany(go => go.GetComponentsInChildren<UndergroundFlow>(true)).Single();
            var objects = sceneRoots.SelectMany(go => go.GetComponentsInChildren<Transform>(true)).ToArray();
            var bars = objects.Single(t => t.name == "Fixed Bars (제어실 남쪽 고정 철창)");
            var desk = objects.Single(t => t.name == "Control Desk (제어실 스위치 책상)");
            var chase = new SerializedObject(flow);
            var hit = (Transform)chase.FindProperty("grateFront").objectReferenceValue;
            if (!hit) throw new InvalidOperationException("2구역 추격의 철창 도착 지점이 비어 있습니다.");
            chase.FindProperty("grateContactHold").floatValue = 0.18f;
            // 붙잡고 노려보는 시간, 불이 나가고 비우는 시간, 문간에 서 있는 시간 (HorrorGrateImpact가 이 박자에 맞춘다).
            chase.FindProperty("gratePressExtra").floatValue = 1.75f;
            chase.FindProperty("grateLeadIn").floatValue = 1.35f;
            chase.FindProperty("grateDoorwayPause").floatValue = 1.05f;
            chase.ApplyModifiedPropertiesWithoutUndo();
            // 엘리베이터가 내려가다 멈추는 연출
            if (!flow.TryGetComponent(out LiftStallScare _)) flow.gameObject.AddComponent<LiftStallScare>();
            var director = new SerializedObject(sceneRoots.SelectMany(go => go.GetComponentsInChildren<IntroDirector>(true)).Single());
            var body = (Rigidbody2D)director.FindProperty("playerBody").objectReferenceValue;
            var move = (Hyunwoo._Scripts.Gameplay.PlayerMove)director.FindProperty("playerMove").objectReferenceValue;

            // Keep the real monster in the corridor. It crosses the line of the steel
            // mullion after it leaves the isolation doorway and hits the adjoining bay.
            Vector3 inward = Vector3.Dot(bars.position - hit.position, bars.up) >= 0f ? bars.up : -bars.up;
            // Keep the impact between the desk's two screen silhouettes when facing the switch.
            Vector3 at = bars.position + bars.right * 0.09f;
            hit.position = at - inward * 0.1f;
            EditorUtility.SetDirty(hit);
            foreach (Transform screen in desk)
            {
                if (screen.name != "Screen" && !screen.name.StartsWith("Monitor (", StringComparison.Ordinal)) continue;
                // Mount both displays flush on their respective outer corners of the 2.4 m console.
                var position = screen.localPosition;
                position.x = Mathf.Sign(position.x) * 0.44f;
                screen.localPosition = position;
                EditorUtility.SetDirty(screen);
            }
            var scar = new GameObject("07 · Control room grate impact");
            scar.transform.SetParent(root, false);
            scar.transform.SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, inward));

            var steel = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Hyunwoo/ClaudeGame/Intro/Textures/cabinet_white_side.png");
            if (!steel) throw new InvalidOperationException("철창 받침의 칠한 철판 사진을 찾지 못했습니다.");
            var post = LowPolyFixtures.Box(scar.transform, "Welded frame post", 0f, 0f, 0.18f, 0.16f,
                0f, 2.04f, new Color32(118, 117, 112, 255), steel, steel, steel, steel);
            post.transform.position = at - bars.right * 0.39f;

            // Light the corridor-facing side of 07 at contact, leaving the rest of the ward dark.
            var lamp = new GameObject("Isolation corridor inspection light");
            lamp.transform.SetParent(scar.transform, false);
            lamp.transform.position = at - inward * 0.72f + bars.right * 0.25f;
            var lightSettings = new SerializedObject(lamp.AddComponent<RaycastLight2D>());
            lightSettings.FindProperty("brightness").floatValue = 1.65f;
            lightSettings.FindProperty("radius").floatValue = 1.8f;
            lightSettings.ApplyModifiedPropertiesWithoutUndo();

            // 문간에 멈춰 선 07이 실루엣으로 보이게, 격리 처치실 안쪽(07 뒤)을 밝힌다. 07 앞면에는 거의 닿지 않는다.
            var via = (Transform)chase.FindProperty("rushVia").objectReferenceValue;
            if (via)
            {
                var back = new GameObject("Isolation doorway backlight");
                back.transform.SetParent(scar.transform, false);
                Vector3 deeper = (via.position - hit.position);
                deeper.z = 0f;
                back.transform.position = via.position + deeper.normalized * 0.95f;
                var backSettings = new SerializedObject(back.AddComponent<RaycastLight2D>());
                backSettings.FindProperty("brightness").floatValue = 1.05f;
                backSettings.FindProperty("radius").floatValue = 1.45f;
                backSettings.ApplyModifiedPropertiesWithoutUndo();
            }

            var pieces = bars.GetComponentsInChildren<RaycastBox2D>(true)
                .Where(box => box.name == "Mid rail" || (box.name.StartsWith("Bar ", StringComparison.Ordinal)
                    && Mathf.Abs(Vector3.Dot(box.transform.position - at, bars.right)) < 0.55f)).ToArray();
            if (pieces.Length < 4) throw new InvalidOperationException("2구역 철창의 가로대와 세로살을 찾지 못했습니다.");

            // 스위치를 누르면 나가는 등: 철창 너머(복도 쪽) 6칸 안에 켜져 있는 등. 격리 처치실 안 등은 문간의 07을 뒤에서 비추게 남는다.
            var corridor = sceneRoots.SelectMany(go => go.GetComponentsInChildren<RaycastLight2D>(true))
                .Where(l => l.enabled && l.gameObject.activeInHierarchy && !l.transform.IsChildOf(root)
                    && Vector3.Dot(l.transform.position - at, inward) < -0.3f
                    && ((Vector2)(l.transform.position - at)).sqrMagnitude < 6f * 6f
                    && !l.name.StartsWith("Isolation Room", StringComparison.Ordinal))
                .ToArray();
            scar.AddComponent<HorrorGrateImpact>().Configure(flow, pieces, lamp.GetComponent<RaycastLight2D>(), corridor, body, move);
            return $"철창 연출: 꺼지는 복도 등 {corridor.Length}개 ({string.Join(", ", corridor.Select(l => l.name))})";
        }
    }
}
