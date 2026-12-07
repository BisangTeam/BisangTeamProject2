using System;
using System.Collections.Generic;
using System.Linq;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEditor;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 관리실 CCTV 뒤 연출(CctvDread)을 IntroDirector 옆에 붙이고 씬의 물건과 잇는다. 여러 번 불러도 같다.
    public static class HorrorCctvSetup
    {
        public static string Build(Transform root)
        {
            var sceneRoots = root.gameObject.scene.GetRootGameObjects();
            var director = sceneRoots.SelectMany(go => go.GetComponentsInChildren<IntroDirector>(true)).Single();
            var so = new SerializedObject(director);
            var monitor = (RaycastBox2D)so.FindProperty("hallMonitor").objectReferenceValue;
            var glow = (GameObject)so.FindProperty("monitorGlow").objectReferenceValue;
            var body = (Rigidbody2D)so.FindProperty("playerBody").objectReferenceValue;
            var move = (PlayerMove)so.FindProperty("playerMove").objectReferenceValue;
            var feeds = so.FindProperty("hallFeed");
            if (!monitor || feeds.arraySize < 7) throw new InvalidOperationException("관리실 CAM 04 모니터나 화면 목록이 비어 있습니다.");
            var noise = (Texture2D)feeds.GetArrayElementAtIndex(5).objectReferenceValue;
            var lost = (Texture2D)feeds.GetArrayElementAtIndex(6).objectReferenceValue;

            var mouths = sceneRoots.SelectMany(go => go.GetComponentsInChildren<VentMouth>(true)).ToArray();
            var office = mouths.Single(m => m.RoomName == "관리실");
            var locker = mouths.Single(m => m.RoomName == "탈의실");

            // 탈의실 쪽 덕트 끝에서 관리실 벽 구멍 바로 뒤까지, 다섯 걸음.
            var path = new Vector2[5];
            for (int i = 0; i < path.Length; i++)
                path[i] = Vector2.Lerp(locker.VentPoint, office.VentPoint, Mathf.Lerp(0.12f, 0.9f, i / (path.Length - 1f)));

            // 관리실 안에서 켜져 있는 등 (사건 때만 켜는 모니터 불빛과 숫자판 불빛은 뺀다).
            Vector2 room = office.RoomPoint;
            Vector2 into = office.transform.up;
            var lamps = new List<RaycastLight2D>();
            foreach (var light in sceneRoots.SelectMany(go => go.GetComponentsInChildren<RaycastLight2D>(true)))
            {
                Vector2 at = light.transform.position;
                if (!light.enabled || !light.gameObject.activeInHierarchy) continue;
                if (glow != null && light.transform.IsChildOf(glow.transform)) continue;
                if ((at - room).sqrMagnitude > 3.2f * 3.2f || Vector2.Dot(at - room, into) < -0.2f) continue;
                lamps.Add(light);
            }

            Texture2D a = IntroBuilder.T(IntroBuilder.VentFeedA), b = IntroBuilder.T(IntroBuilder.VentFeedB);
            if (!director.TryGetComponent(out CctvDread dread)) dread = director.gameObject.AddComponent<CctvDread>();
            dread.Configure(monitor, glow, a && b ? new[] { a, b } : Array.Empty<Texture2D>(), noise, lost, office, path,
                lamps.ToArray(), body, move);
            EditorUtility.SetDirty(dread);
            return $"관리실 연출: 등 {lamps.Count}개 ({string.Join(", ", lamps.Select(l => l.name))}), " +
                   (a && b ? "환풍구 화면 있음" : "환풍구 화면 없음 (플레이 중에 '관리실 환풍구 화면 찍기'를 돌린 뒤 다시 지을 것)");
        }
    }
}
