using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using Jun.Enemies;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 07의 입체 몸. JUN의 07 그림(Monster3_default)을 앞에서 비춰 입힌 저폴리 몸을 코드로 짓고, 뼈대를 매 프레임 움직인다.
    //  · 몸: 커다란 머리(두개골 + 얼굴 + 턱), 긴 목, 갈비뼈 몸통, 무릎까지 닿는 긴 팔과 큰 손(손가락 다섯), 가는 다리.
    //    그림 속 자리 그대로 뼈를 세웠기 때문에 정면에서 보면 JUN의 그림과 같고, 옆·뒤·위에서 보면 그 모습대로 보인다.
    //  · 움직임은 TemporaryMonsterAI의 상태를 따른다. 배회는 한쪽 다리를 끄는 느린 걸음, 몰래 다가올 때는 웅크린 걸음,
    //    노려볼 때는 고개를 옆으로 꺾고 턱이 벌어지며, 쫓을 때는 몸을 숙이고 팔을 앞으로 뻗어 달린다. 가끔 목과 손가락이 경련한다.
    //  · 환풍구 밑에서는 VentStalker가 GazeTarget과 ReachUp을 넣어 고개를 젖혀 위를 올려다보고 팔을 뻗게 한다.
    // 그림은 RaycastMesh2D가 렌더러에 넘긴다. 빌보드(RaycastSprite2D)는 그리지 않게 하고, 눈 맞춤 검사가 찾을 수 있게 그 이름으로 픽셀을 적는다.
    [DefaultExecutionOrder(-40)]
    public sealed class MonsterModel3D : MonoBehaviour
    {
        [SerializeField, Tooltip("JUN의 07 정면 그림 (Monster3_default). Read/Write가 켜져 있어야 한다")]
        private Texture2D skin;
        [SerializeField] private RaycastMesh2D mesh;
        [SerializeField] private RaycastSprite2D billboard;
        [SerializeField] private TemporaryMonsterAI ai;
        [SerializeField] private Transform player;
        [SerializeField, Tooltip("그림 전체 높이 (프리팹 빌보드 높이와 같게)")]
        private float spriteHeight = 0.935f;

        // ── 다른 스크립트가 넣는 것 (환풍구) ──
        // 올려다볼 곳 (월드 x, y와 높이 z). 비우면 평소대로 본다.
        public Vector3? GazeTarget { get; set; }
        // 0이면 팔을 내리고, 1이면 두 팔을 위로 곧게 뻗는다.
        public float ReachUp { get; set; }
        // 지금 몸이 바라보는 방향 (월드)
        public Vector2 Facing => new(Mathf.Cos(_heading), Mathf.Sin(_heading));

        #region 뼈대 (그림 픽셀로 잰 처음 자세)

        // 그림 픽셀 → 몸 좌표. x: 그림 오른쪽(07의 왼쪽), y: 07의 앞, z: 위. 몸 가운데는 그림 x 305.
        private const float ImageW = 644f, ImageH = 1222f, CenterPx = 305f;
        private float _s;
        private Vector3 L(float px, float py, float depthPx = 0f) => new((px - CenterPx) * _s, depthPx * _s, (ImageH - py) * _s);

        private Vector3 _pelvis, _waist, _chest, _neck, _headBase, _cranium, _face, _jaw, _jawPivot;
        private Vector3 _shoulderA, _shoulderB, _elbowA, _elbowB, _wristA, _wristB;
        private Vector3 _hipA, _hipB, _kneeA, _kneeB, _ankleA, _ankleB;

        private void Rest()
        {
            _s = spriteHeight / ImageH;
            _pelvis = L(305, 735);
            _waist = L(318, 640, 4);
            _chest = L(332, 520, 6);
            _neck = L(345, 448, -8);
            _headBase = L(322, 392, -4);
            _cranium = L(272, 205, -12);
            _face = L(292, 332, 48);
            _jawPivot = L(300, 352, 28);
            _jaw = L(300, 384, 62);
            _shoulderA = L(222, 478);
            _shoulderB = L(462, 485);
            _elbowA = L(112, 755);
            _elbowB = L(522, 765);
            _wristA = L(92, 925);
            _wristB = L(550, 945);
            _hipA = L(250, 770);
            _hipB = L(362, 770);
            _kneeA = L(238, 965, 6);
            _kneeB = L(370, 960, 6);
            _ankleA = L(240, 1168);
            _ankleB = L(370, 1158);
        }

        #endregion

        #region 자세

        private struct Pose
        {
            public float Lean, Roll, Twist, Bend, Bob;
            public float NeckPitch, NeckRoll, NeckYaw, HeadPitch, HeadRoll, HeadYaw, Jaw;
            public float FlexA, FlexB, AbdA, AbdB, ElbowA, ElbowB, WristA, WristB, CurlA, CurlB, Spread;
            public float HipA, HipB, KneeA, KneeB, AnkleA, AnkleB;

            public void Blend(in Pose target, float k)
            {
                Lean += (target.Lean - Lean) * k; Roll += (target.Roll - Roll) * k; Twist += (target.Twist - Twist) * k;
                Bend += (target.Bend - Bend) * k; Bob += (target.Bob - Bob) * k;
                NeckPitch += (target.NeckPitch - NeckPitch) * k; NeckRoll += (target.NeckRoll - NeckRoll) * k;
                NeckYaw += (target.NeckYaw - NeckYaw) * k; HeadPitch += (target.HeadPitch - HeadPitch) * k;
                HeadRoll += (target.HeadRoll - HeadRoll) * k; HeadYaw += (target.HeadYaw - HeadYaw) * k; Jaw += (target.Jaw - Jaw) * k;
                FlexA += (target.FlexA - FlexA) * k; FlexB += (target.FlexB - FlexB) * k; AbdA += (target.AbdA - AbdA) * k;
                AbdB += (target.AbdB - AbdB) * k; ElbowA += (target.ElbowA - ElbowA) * k; ElbowB += (target.ElbowB - ElbowB) * k;
                WristA += (target.WristA - WristA) * k; WristB += (target.WristB - WristB) * k;
                CurlA += (target.CurlA - CurlA) * k; CurlB += (target.CurlB - CurlB) * k; Spread += (target.Spread - Spread) * k;
                HipA += (target.HipA - HipA) * k; HipB += (target.HipB - HipB) * k; KneeA += (target.KneeA - KneeA) * k;
                KneeB += (target.KneeB - KneeB) * k; AnkleA += (target.AnkleA - AnkleA) * k; AnkleB += (target.AnkleB - AnkleB) * k;
            }
        }

        private Pose _pose;
        private float _heading, _phase, _speed, _twitchAt, _listenUntil, _lungeUntil, _roarUntil, _checkUntil;
        private float _twitchRoll, _twitchYaw, _twitchArm, _fingerNoise;
        private Vector2 _lastPosition, _checkAt;
        private bool _placed;

        #endregion

        private readonly Writer _writer = new();
        private Vector3[] _local = System.Array.Empty<Vector3>();
        private Vector3[] _localNormals = System.Array.Empty<Vector3>();

        private void Awake()
        {
            if (!ai) ai = GetComponentInParent<TemporaryMonsterAI>();
            if (!billboard) billboard = GetComponentInChildren<RaycastSprite2D>(true);
            if (!mesh) mesh = GetComponent<RaycastMesh2D>();
            if (!mesh) mesh = gameObject.AddComponent<RaycastMesh2D>();
            Rest();
            Build();
            _heading = -Mathf.PI * 0.5f;
        }

        private void OnEnable()
        {
            UpdateVisibility();
            if (ai)
            {
                ai.Listening += OnListening;
                ai.Found += OnFound;
                ai.GaveUp += OnGaveUp;
                ai.SpotChecked += OnSpotChecked;
            }
            _placed = false;
        }

        private void OnDisable()
        {
            if (billboard) billboard.DrawnByMesh = false;
            if (mesh) mesh.Visible = false;
            if (ai)
            {
                ai.Listening -= OnListening;
                ai.Found -= OnFound;
                ai.GaveUp -= OnGaveUp;
                ai.SpotChecked -= OnSpotChecked;
            }
        }

        private void OnListening() => _listenUntil = Time.time + 2.6f;
        private void OnFound(HidingSpot2D spot) => _lungeUntil = Time.time + 0.9f;
        private void OnGaveUp() => _roarUntil = Time.time + 1.4f;

        private void OnSpotChecked(HidingSpot2D spot)
        {
            if (!spot) return;
            _checkAt = spot.transform.position;
            _checkUntil = Time.time + 3f;
        }

        #region 짓기

        private void Build()
        {
            _writer.Begin(true, null, null);
            Generate(RestPose());
            int count = _writer.Count;
            _local = new Vector3[count];
            _localNormals = new Vector3[count];
            var uv = new Vector2[count];
            float[] tint = new float[count];
            for (int i = 0; i < count; i++)
            {
                uv[i] = SkinUv(_writer.P[i], _writer.N[i], (Part)_writer.Parts[i]);
                tint[i] = _writer.N[i].y < -0.3f ? 0.76f : 1f;
            }
            mesh.Allocate(count, _writer.Tris.ToArray(), uv);
            for (int i = 0; i < count; i++) mesh.Tint[i] = tint[i];
            mesh.Texture = PrepareSkin(skin);
            mesh.PickAs = billboard;
        }

        // 그림을 정면에서 몸에 비춘다. 뒤통수·등은 얼굴·배 구멍 대신 정수리·가슴 살갗을 쓴다.
        private Vector2 SkinUv(Vector3 p, Vector3 n, Part part)
        {
            float px = p.x / _s + CenterPx;
            float py = ImageH - p.z / _s;
            switch (part)
            {
                case Part.Cranium when n.y < -0.1f:
                case Part.Neck when n.y < -0.2f:
                    // 뒤통수: 정수리 살갗(그림 y 70~250)
                    py = Mathf.Lerp(250f, 75f, Mathf.InverseLerp(410f, 60f, py));
                    break;
                case Part.Torso when n.y < -0.25f:
                    // 등: 가슴 위쪽 살갗
                    py = Mathf.Lerp(462f, 560f, Mathf.InverseLerp(440f, 800f, py));
                    break;
                case Part.Face when n.y < 0.2f:
                case Part.Jaw when n.y < 0.1f:
                    // 얼굴 옆과 아래: 볼 살갗
                    px = Mathf.Lerp(px, 395f, 0.55f);
                    break;
            }
            return new Vector2(Mathf.Clamp01(px / ImageW), Mathf.Clamp01((ImageH - py) / ImageH));
        }

        // 그림 가장자리 밖(투명한 곳)은 가까운 살갗 색으로 채운다. 몸 모서리에서 그림 밖을 집어도 구멍이 나지 않게.
        private static Texture2D PrepareSkin(Texture2D source)
        {
            if (source == null || !source.isReadable)
            {
                var plain = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                plain.SetPixels32(new[] { new Color32(120, 98, 80, 255), new Color32(110, 90, 74, 255), new Color32(116, 92, 78, 255), new Color32(104, 86, 70, 255) });
                plain.Apply(false, false);
                return plain;
            }
            Color32[] src = source.GetPixels32();
            int sw = source.width, sh = source.height;
            int w = Mathf.Max(8, sw / 2), h = Mathf.Max(8, sh / 2);
            var dst = new Color32[w * h];
            var solid = new bool[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int r = 0, g = 0, b = 0, n = 0;
                for (int dy = 0; dy < 2; dy++)
                for (int dx = 0; dx < 2; dx++)
                {
                    int sx = Mathf.Min(sw - 1, x * 2 + dx), sy = Mathf.Min(sh - 1, y * 2 + dy);
                    Color32 c = src[sy * sw + sx];
                    if (c.a < 110) continue;
                    r += c.r; g += c.g; b += c.b; n++;
                }
                if (n == 0) continue;
                dst[y * w + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
                solid[y * w + x] = true;
            }
            // 바깥으로 번지기
            var next = new Color32[dst.Length];
            var nextSolid = new bool[dst.Length];
            for (int pass = 0; pass < 14; pass++)
            {
                System.Array.Copy(dst, next, dst.Length);
                System.Array.Copy(solid, nextSolid, solid.Length);
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (solid[i]) continue;
                    int r = 0, g = 0, b = 0, n = 0;
                    if (x > 0 && solid[i - 1]) Add(dst[i - 1], ref r, ref g, ref b, ref n);
                    if (x < w - 1 && solid[i + 1]) Add(dst[i + 1], ref r, ref g, ref b, ref n);
                    if (y > 0 && solid[i - w]) Add(dst[i - w], ref r, ref g, ref b, ref n);
                    if (y < h - 1 && solid[i + w]) Add(dst[i + w], ref r, ref g, ref b, ref n);
                    if (n == 0) continue;
                    // 번진 곳은 조금 어둡게 (몸 가장자리 그늘)
                    next[i] = new Color32((byte)(r * 0.92f / n), (byte)(g * 0.9f / n), (byte)(b * 0.9f / n), 255);
                    nextSolid[i] = true;
                }
                System.Array.Copy(next, dst, dst.Length);
                System.Array.Copy(nextSolid, solid, solid.Length);
            }
            for (int i = 0; i < dst.Length; i++)
                if (!solid[i]) dst[i] = new Color32(96, 78, 66, 255);
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "07 skin (3D)",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(dst);
            texture.Apply(false, false);
            return texture;
        }

        private static void Add(Color32 c, ref int r, ref int g, ref int b, ref int n)
        {
            r += c.r;
            g += c.g;
            b += c.b;
            n++;
        }

        #endregion

        #region 매 프레임

        private bool UpdateVisibility()
        {
            bool useMesh = VentCrawler.Inside || !billboard;
            mesh.Visible = useMesh;
            if (billboard) billboard.DrawnByMesh = useMesh;
            return useMesh;
        }

        private void LateUpdate()
        {
            if (!UpdateVisibility())
            {
                _placed = false;
                return;
            }
            float dt = Time.deltaTime;
            Vector2 position = transform.position;
            if (!_placed)
            {
                _lastPosition = position;
                _placed = true;
            }
            Vector2 delta = position - _lastPosition;
            _lastPosition = position;
            // 순간이동(다시 깨어남, 잡힌 뒤 옮김)은 걸음으로 치지 않는다.
            if (delta.magnitude > 1f) delta = Vector2.zero;
            float instant = dt > 0f ? delta.magnitude / dt : 0f;
            _speed = Mathf.Lerp(_speed, instant, 1f - Mathf.Exp(-dt * 8f));

            if (dt > 0f)
            {
                UpdateHeading(delta, dt);
                Pose target = Animate(dt);
                _pose.Blend(target, 1f - Mathf.Exp(-dt * 9f));
            }

            _writer.Begin(false, _local, _localNormals);
            Generate(_pose);
            Ground();
            ToWorld(position);
        }

        private void UpdateHeading(Vector2 delta, float dt)
        {
            float? want = null;
            var state = ai ? ai.CurrentState : TemporaryMonsterAI.State.Wander;
            Vector2 toPlayer = player ? (Vector2)player.position - (Vector2)transform.position : Vector2.zero;
            if (GazeTarget.HasValue)
            {
                Vector2 to = new Vector2(GazeTarget.Value.x, GazeTarget.Value.y) - (Vector2)transform.position;
                if (to.sqrMagnitude > 0.0004f) want = Mathf.Atan2(to.y, to.x);
            }
            else if (Time.time < _checkUntil)
            {
                Vector2 to = _checkAt - (Vector2)transform.position;
                if (to.sqrMagnitude > 0.0004f) want = Mathf.Atan2(to.y, to.x);
            }
            else if (ai && (state == TemporaryMonsterAI.State.Notice || (ai.SeesPlayer && state != TemporaryMonsterAI.State.Wander))
                     && toPlayer.sqrMagnitude > 0.0004f && (_speed < 0.3f || state == TemporaryMonsterAI.State.Notice))
                want = Mathf.Atan2(toPlayer.y, toPlayer.x);
            else if (delta.sqrMagnitude > 0.000001f && _speed > 0.12f)
                want = Mathf.Atan2(delta.y, delta.x);
            if (!want.HasValue) return;
            float rate = (state == TemporaryMonsterAI.State.Chase ? 7f : 3.4f) * dt;
            float diff = Mathf.DeltaAngle(_heading * Mathf.Rad2Deg, want.Value * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            _heading += Mathf.Clamp(diff, -rate, rate);
        }

        private static Pose RestPose() => new();

        // 상태에 맞는 목표 자세. 걸음 위상과 경련은 여기서 돌린다.
        private Pose Animate(float dt)
        {
            float now = Time.time;
            var state = ai ? ai.CurrentState : TemporaryMonsterAI.State.Wander;
            bool chase = state == TemporaryMonsterAI.State.Chase;
            bool stalk = state == TemporaryMonsterAI.State.Stalk;
            bool notice = state == TemporaryMonsterAI.State.Notice;
            bool search = state == TemporaryMonsterAI.State.Search || state == TemporaryMonsterAI.State.Investigate;

            float stride = chase ? 0.95f : stalk ? 0.42f : 0.5f;
            _phase += _speed * dt / stride * Mathf.PI;
            float moving = Mathf.Clamp01(_speed / 0.35f);
            float run = Mathf.Clamp01((_speed - 1.4f) / 1.4f);
            float sinA = Mathf.Sin(_phase), cosA = Mathf.Cos(_phase);

            var p = new Pose();

            // ── 다리: 한쪽(B)을 조금 끈다 ──
            float legSwing = Mathf.Lerp(24f, 44f, run) * moving;
            p.HipA = legSwing * sinA;
            p.HipB = -legSwing * 0.72f * sinA;
            p.KneeA = 6f + moving * Mathf.Lerp(38f, 78f, run) * Mathf.Pow(Mathf.Max(0f, cosA), 1.4f);
            p.KneeB = 4f + moving * Mathf.Lerp(18f, 62f, run) * Mathf.Pow(Mathf.Max(0f, -cosA), 1.4f);
            p.AnkleA = -p.HipA * 0.3f;
            p.AnkleB = 10f * moving * (1f - run);
            p.Roll = moving * (5f * sinA - 3f);
            p.Twist = moving * Mathf.Lerp(7f, 12f, run) * sinA;
            p.Bob = moving * Mathf.Lerp(0.006f, 0.02f, run) * Mathf.Abs(Mathf.Cos(_phase));

            // ── 팔: 무겁게 늘어져 걸음 반대로 흔들린다 ──
            float armSwing = Mathf.Lerp(14f, 30f, run) * moving;
            p.FlexA = -armSwing * Mathf.Sin(_phase - 0.5f) + 4f;
            p.FlexB = armSwing * Mathf.Sin(_phase - 0.5f) + 4f;
            p.AbdA = 6f;
            p.AbdB = 6f;
            p.ElbowA = 10f + 6f * moving;
            p.ElbowB = 12f + 6f * moving;
            p.CurlA = 0.35f;
            p.CurlB = 0.3f;
            p.Spread = 0.3f;

            // ── 몸통과 고개 ──
            p.Lean = 6f + 4f * moving;
            p.Bend = 4f;
            p.HeadRoll = 8f;
            p.NeckPitch = 4f;
            p.HeadYaw = -p.Twist * 0.6f;
            p.HeadPitch = -2f + 3f * Mathf.Sin(_phase * 2f) * moving;

            // 숨: 가만히 있을 때 어깨가 오르내린다
            float breath = Mathf.Sin(now * 1.7f);
            p.Bend += breath * 1.5f * (1f - moving);
            p.NeckPitch += breath * 1.2f;

            if (chase)
            {
                p.Lean = Mathf.Lerp(16f, 30f, run);
                p.Bend = 10f;
                p.NeckPitch = -18f;
                p.HeadPitch = -10f + 6f * Mathf.Sin(_phase * 2f);
                p.HeadRoll = 4f + 8f * Mathf.Sin(_phase);
                p.Jaw = 0.75f + 0.25f * Mathf.Sin(now * 9f);
                // 팔을 앞으로 뻗어 허우적거린다
                p.FlexA = 62f + 28f * Mathf.Sin(_phase + 0.6f);
                p.FlexB = 62f - 28f * Mathf.Sin(_phase + 0.6f);
                p.AbdA = 14f;
                p.AbdB = 14f;
                p.ElbowA = 18f + 14f * Mathf.Max(0f, Mathf.Sin(_phase));
                p.ElbowB = 18f + 14f * Mathf.Max(0f, -Mathf.Sin(_phase));
                p.CurlA = 0.15f;
                p.CurlB = 0.15f;
                p.Spread = 1f;
            }
            else if (stalk)
            {
                // 웅크리고 천천히. 고개를 낮게 내밀고 한쪽으로 기울인다.
                p.Lean = 22f;
                p.Bend = 12f;
                p.HipA += 18f;
                p.HipB += 18f;
                p.KneeA += 30f;
                p.KneeB += 30f;
                p.AnkleA -= 10f;
                p.AnkleB -= 10f;
                p.NeckPitch = -14f;
                p.HeadPitch = 4f;
                p.HeadRoll = 18f + 4f * Mathf.Sin(now * 0.9f);
                p.FlexA = 24f + 6f * Mathf.Sin(now * 1.3f);
                p.FlexB = 30f + 6f * Mathf.Sin(now * 1.1f + 1f);
                p.ElbowA = 30f;
                p.ElbowB = 26f;
                p.CurlA = 0.5f + 0.3f * Mathf.Sin(now * 2.1f);
                p.CurlB = 0.5f + 0.3f * Mathf.Sin(now * 2.6f + 2f);
                p.Jaw = 0.2f;
            }
            else if (notice)
            {
                // 멈춰서 고개를 옆으로 꺾고 노려본다. 턱이 천천히 벌어진다.
                p.Lean = 12f;
                p.Bend = 6f;
                p.NeckPitch = -6f;
                p.HeadRoll = 28f;
                p.HeadPitch = 4f;
                p.Jaw = 0.55f;
                p.FlexA = 14f;
                p.FlexB = 18f;
                p.AbdA = 16f;
                p.AbdB = 16f;
                p.ElbowA = 24f;
                p.ElbowB = 24f;
                p.Spread = 1f;
                p.CurlA = 0.1f + 0.25f * Mathf.PerlinNoise(now * 6f, 0.3f);
                p.CurlB = 0.1f + 0.25f * Mathf.PerlinNoise(now * 6f, 2.3f);
            }
            else if (search && moving < 0.3f)
            {
                // 멈춰서 주위를 훑는다
                p.Lean = 18f;
                p.NeckPitch = -6f;
                p.HeadYaw = 38f * Mathf.Sin(now * 0.8f);
                p.HeadRoll = 12f;
            }

            // 숨을 곳을 들여다본다: 몸을 숙이고 한 팔을 뻗는다
            if (now < _checkUntil)
            {
                p.Lean = 30f;
                p.Bend = 12f;
                p.NeckPitch = -12f;
                p.HeadRoll = 22f;
                p.HeadYaw = 0f;
                p.FlexB = 74f;
                p.ElbowB = 14f;
                p.CurlB = 0.6f + 0.3f * Mathf.Sin(now * 5f);
                p.Spread = 0.6f;
            }

            // 귀를 기울인다: 고개를 기울이고 천천히 돌린다
            if (now < _listenUntil && !chase && !notice)
            {
                float t = 1f - (_listenUntil - now) / 2.6f;
                p.HeadRoll = 26f;
                p.HeadYaw = Mathf.Lerp(-30f, 34f, Mathf.SmoothStep(0f, 1f, t));
                p.NeckPitch = -4f;
                p.Lean = 10f;
            }

            // 숨은 사람을 찾았다 / 놓치고 물러난다
            if (now < _lungeUntil)
            {
                p.Lean = 34f;
                p.FlexA = p.FlexB = 92f;
                p.ElbowA = p.ElbowB = 6f;
                p.Spread = 1f;
                p.CurlA = p.CurlB = 0f;
                p.Jaw = 1f;
                p.NeckPitch = -24f;
            }
            if (now < _roarUntil)
            {
                p.Lean = -8f;
                p.NeckPitch = -24f;
                p.HeadPitch = -30f;
                p.Jaw = 1f;
                p.AbdA = p.AbdB = 46f;
                p.FlexA = p.FlexB = 20f;
                p.ElbowA = p.ElbowB = 30f;
                p.Spread = 1f;
            }

            // 환풍구 밑: 고개를 젖혀 올려다보고, 필요하면 팔을 위로 뻗는다
            if (GazeTarget.HasValue)
            {
                Vector3 target = GazeTarget.Value;
                Vector2 flat = new Vector2(target.x, target.y) - (Vector2)transform.position;
                float rise = target.z - 0.78f;
                float up = Mathf.Atan2(rise, Mathf.Max(0.05f, flat.magnitude)) * Mathf.Rad2Deg;
                p.Lean = Mathf.Lerp(p.Lean, -6f, 0.8f);
                p.NeckPitch = -Mathf.Clamp(up * 0.45f, 0f, 40f);
                p.HeadPitch = -Mathf.Clamp(up * 0.6f, 0f, 52f);
                p.HeadRoll = 14f + 6f * Mathf.Sin(now * 0.7f);
                p.HeadYaw = 0f;
                p.Jaw = Mathf.Max(p.Jaw, 0.35f);
            }
            float reach = Mathf.Clamp01(ReachUp);
            if (reach > 0f)
            {
                p.FlexA = Mathf.Lerp(p.FlexA, 168f, reach);
                p.FlexB = Mathf.Lerp(p.FlexB, 160f + 8f * Mathf.Sin(now * 7f), reach);
                p.AbdA = Mathf.Lerp(p.AbdA, 8f, reach);
                p.AbdB = Mathf.Lerp(p.AbdB, 8f, reach);
                p.ElbowA = Mathf.Lerp(p.ElbowA, 4f, reach);
                p.ElbowB = Mathf.Lerp(p.ElbowB, 10f, reach);
                p.Spread = Mathf.Lerp(p.Spread, 1f, reach);
                p.CurlA = Mathf.Lerp(p.CurlA, 0.1f + 0.4f * Mathf.PerlinNoise(now * 8f, 5f), reach);
                p.CurlB = Mathf.Lerp(p.CurlB, 0.1f + 0.4f * Mathf.PerlinNoise(now * 8f, 9f), reach);
                p.KneeA += 10f * reach;
                p.KneeB += 10f * reach;
            }

            // ── 경련: 가끔 목이 꺾이고 손가락이 오그라든다 ──
            if (now >= _twitchAt)
            {
                _twitchAt = now + Random.Range(chase ? 0.6f : 1.4f, chase ? 1.6f : 4.2f);
                _twitchRoll = Random.Range(-22f, 22f);
                _twitchYaw = Random.Range(-18f, 18f);
                _twitchArm = Random.Range(-10f, 14f);
            }
            float decay = 1f - Mathf.Exp(-dt * 2.2f);
            _twitchRoll -= _twitchRoll * decay;
            _twitchYaw -= _twitchYaw * decay;
            _twitchArm -= _twitchArm * decay;
            _fingerNoise = Mathf.PerlinNoise(now * 3.3f, 7.7f);
            p.HeadRoll += _twitchRoll;
            p.HeadYaw += _twitchYaw;
            p.FlexA += _twitchArm;
            p.CurlA += 0.2f * (_fingerNoise - 0.5f);
            p.CurlB -= 0.2f * (_fingerNoise - 0.5f);
            return p;
        }

        // 몸 좌표 → 월드. 07이 바라보는 쪽이 몸의 +y, 07의 왼쪽(그림 오른쪽)이 +x.
        private void ToWorld(Vector2 root)
        {
            var forward = new Vector2(Mathf.Cos(_heading), Mathf.Sin(_heading));
            var left = new Vector2(-forward.y, forward.x);
            Vector3[] world = mesh.Vertices;
            Vector3[] normals = mesh.Normals;
            int count = Mathf.Min(world.Length, _writer.Count);
            Vector3 min = new(float.MaxValue, float.MaxValue, float.MaxValue), max = -min;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = _local[i];
                Vector2 flat = root + left * p.x + forward * p.y;
                var w = new Vector3(flat.x, flat.y, p.z);
                world[i] = w;
                min = Vector3.Min(min, w);
                max = Vector3.Max(max, w);
                Vector3 n = _localNormals[i];
                Vector2 nf = left * n.x + forward * n.y;
                normals[i] = new Vector3(nf.x, nf.y, n.z);
            }
            mesh.BoundsCenter = (min + max) * 0.5f;
            mesh.BoundsRadius = (max - min).magnitude * 0.5f + 0.05f;
        }

        // 가장 낮은 발바닥이 바닥에 닿게 몸 전체를 올리거나 내린다.
        private void Ground()
        {
            float lowest = float.MaxValue;
            for (int i = _footStart; i < _footEnd && i < _writer.Count; i++) lowest = Mathf.Min(lowest, _local[i].z);
            if (lowest == float.MaxValue) return;
            float shift = -lowest + _pose.Bob;
            for (int i = 0; i < _writer.Count; i++) _local[i].z += shift;
        }

        #endregion

        #region 몸 만들기

        private enum Part : byte { Torso, Neck, Cranium, Face, Jaw, Arm, Hand, Leg, Foot }

        private int _footStart, _footEnd;

        private static Quaternion Q(float degrees, Vector3 axis) => Quaternion.AngleAxis(degrees, axis);
        private static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;

        // 자세 하나로 정점을 만든다. 처음(짓기)에는 삼각형까지 적고, 그 뒤로는 자리만 다시 적는다.
        private void Generate(Pose p)
        {
            // 몸통
            Quaternion pelvisRot = Q(-p.Twist, Z) * Q(p.Roll, Y) * Q(-p.Lean, X);
            Vector3 pelvis = _pelvis;
            Quaternion waistRot = pelvisRot * Q(-p.Bend * 0.5f, X);
            Vector3 waist = pelvis + pelvisRot * (_waist - _pelvis);
            Quaternion chestRot = waistRot * Q(-p.Bend * 0.5f, X) * Q(p.Twist * 0.5f, Z);
            Vector3 chest = waist + waistRot * (_chest - _waist);
            Quaternion neckRot = chestRot * Q(-p.NeckYaw, Z) * Q(p.NeckRoll, Y) * Q(-p.NeckPitch, X);
            Vector3 neck = chest + chestRot * (_neck - _chest);
            Quaternion headRot = neckRot * Q(-p.HeadYaw, Z) * Q(p.HeadRoll, Y) * Q(-p.HeadPitch, X);
            Vector3 headBase = neck + neckRot * (_headBase - _neck);

            Torso(pelvis, pelvisRot, waist, waistRot, chest, chestRot);
            Tube(neck, headBase, neckRot, 4, 40f, 34f, 4f, 7, Part.Neck);

            Vector3 cranium = headBase + headRot * (_cranium - _headBase);
            Ellipsoid(cranium, headRot, new Vector3(172f, 150f, 146f) * _s, 10, 16, Part.Cranium);
            Vector3 face = headBase + headRot * (_face - _headBase);
            Ellipsoid(face, headRot, new Vector3(112f, 80f, 78f) * _s, 8, 12, Part.Face);
            Quaternion jawRot = headRot * Q(-p.Jaw * 26f, X);
            Vector3 jawPivot = headBase + headRot * (_jawPivot - _headBase);
            Vector3 jaw = jawPivot + jawRot * (_jaw - _jawPivot);
            Ellipsoid(jaw, jawRot, new Vector3(80f, 54f, 36f) * _s, 6, 10, Part.Jaw);

            // 팔
            Arm(chest, chestRot, _shoulderA, _elbowA, _wristA, p.FlexA, p.AbdA, p.ElbowA, p.WristA, p.CurlA, p.Spread, -1f);
            Arm(chest, chestRot, _shoulderB, _elbowB, _wristB, p.FlexB, p.AbdB, p.ElbowB, p.WristB, p.CurlB, p.Spread, 1f);

            // 다리 (몸통 숙임은 따라가지 않는다)
            Quaternion legBase = Q(p.Roll * 0.3f, Y);
            _footStart = int.MaxValue;
            _footEnd = 0;
            Leg(pelvis, pelvisRot, legBase, _hipA, _kneeA, _ankleA, p.HipA, p.KneeA, p.AnkleA, -1f);
            Leg(pelvis, pelvisRot, legBase, _hipB, _kneeB, _ankleB, p.HipB, p.KneeB, p.AnkleB, 1f);
        }

        private void Torso(Vector3 pelvis, Quaternion pelvisRot, Vector3 waist, Quaternion waistRot, Vector3 chest, Quaternion chestRot)
        {
            // (그림 y, 가운데 x, 반폭, 반두께, 앞뒤 치우침, 뼈: 0 골반 1 허리 2 가슴)
            (float py, float cx, float hw, float hd, float dy, int bone)[] rings =
            {
                (798, 305, 52, 46, 0, 0), (762, 305, 98, 70, 0, 0), (705, 312, 100, 72, 2, 0),
                (650, 318, 98, 74, 6, 1), (595, 325, 124, 82, 10, 1), (545, 332, 160, 90, 10, 2),
                (497, 337, 172, 86, 4, 2), (463, 340, 156, 74, -2, 2), (442, 342, 92, 58, -6, 2)
            };
            const int sides = 14;
            int first = _writer.Count;
            foreach (var r in rings)
            {
                Vector3 rest = L(r.cx, r.py, r.dy);
                Vector3 joint = r.bone == 0 ? _pelvis : r.bone == 1 ? _waist : _chest;
                Vector3 at = r.bone == 0 ? pelvis : r.bone == 1 ? waist : chest;
                Quaternion rot = r.bone == 0 ? pelvisRot : r.bone == 1 ? waistRot : chestRot;
                Vector3 center = at + rot * (rest - joint);
                float hw = r.hw * _s, hd = r.hd * _s;
                for (int j = 0; j < sides; j++)
                {
                    float a = j * Mathf.PI * 2f / sides;
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    _writer.V(center + rot * new Vector3(c * hw, s * hd, 0f), (rot * new Vector3(c / hw, s / hd, 0f)).normalized, Part.Torso);
                }
            }
            int bottom = _writer.V(pelvis + pelvisRot * (L(305, 806) - _pelvis), pelvisRot * -Z, Part.Torso);
            int top = _writer.V(chest + chestRot * (L(342, 432, -6) - _chest), chestRot * Z, Part.Torso);
            if (!_writer.Topology) return;
            for (int i = 0; i + 1 < rings.Length; i++)
                Quads(first + i * sides, first + (i + 1) * sides, sides);
            Fan(bottom, first, sides, true);
            Fan(top, first + (rings.Length - 1) * sides, sides, false);
        }

        private void Arm(Vector3 chest, Quaternion chestRot, Vector3 shoulderRest, Vector3 elbowRest, Vector3 wristRest,
            float flex, float abduct, float elbowBend, float wristBend, float curl, float spread, float side)
        {
            Vector3 shoulder = chest + chestRot * (shoulderRest - _chest);
            Quaternion upper = chestRot * Q(abduct * -side, Y) * Q(flex, X);
            Vector3 elbow = shoulder + upper * (elbowRest - shoulderRest);
            Quaternion lower = upper * Q(elbowBend, X);
            Vector3 wrist = elbow + lower * (wristRest - elbowRest);
            Quaternion hand = lower * Q(wristBend, X) * Q(70f * side, Z);

            Tube(shoulder + upper * new Vector3(0f, 0f, 8f * _s), elbow, upper, 5, 54f, 44f, 8f, 9, Part.Arm);
            Tube(elbow, wrist, lower, 5, 50f, 40f, 14f, 9, Part.Arm);

            // 손등이 앞을 보게 비튼다 (그림처럼 앞에서 손가락이 펼쳐져 보인다). 손가락은 아래로 늘어져 있다가 손바닥 쪽으로 오그라든다.
            Vector3 palm = wrist + hand * new Vector3(0f, 0f, -46f * _s);
            Ellipsoid(palm, hand, new Vector3(21f, 52f, 54f) * _s, 6, 8, Part.Hand);
            float[] offsets = { -32f, -11f, 10f, 30f };
            float[] lengths = { 42f, 50f, 47f, 37f };
            for (int f = 0; f < offsets.Length; f++)
            {
                float fan = (offsets[f] / 30f) * (6f + 10f * spread);
                Quaternion baseRot = hand * Q(fan, X);
                Vector3 knuckle = wrist + hand * new Vector3(0f, offsets[f] * _s, -88f * _s);
                float bend = curl * 55f;
                Quaternion r1 = baseRot * Q(bend * side, Y);
                Vector3 mid = knuckle + r1 * new Vector3(0f, 0f, -lengths[f] * _s);
                Quaternion r2 = r1 * Q(bend * 1.2f * side, Y);
                Vector3 tip = mid + r2 * new Vector3(0f, 0f, -lengths[f] * 0.85f * _s);
                Tube(knuckle, mid, r1, 2, 12f, 10f, 0f, 5, Part.Hand);
                Tube(mid, tip, r2, 2, 10f, 6f, 0f, 5, Part.Hand);
            }
            // 엄지: 손바닥 앞쪽에서 아래 앞으로
            Quaternion thumbRot = hand * Q(30f + 20f * spread, X) * Q(curl * 30f * side, Y);
            Vector3 thumbBase = wrist + hand * new Vector3(0f, 40f * _s, -48f * _s);
            Vector3 thumbTip = thumbBase + thumbRot * new Vector3(0f, 0f, -52f * _s);
            Tube(thumbBase, thumbTip, thumbRot, 3, 11f, 7f, 0f, 5, Part.Hand);
        }

        private void Leg(Vector3 pelvis, Quaternion pelvisRot, Quaternion legBase, Vector3 hipRest, Vector3 kneeRest,
            Vector3 ankleRest, float hipFlex, float kneeBend, float ankleBend, float side)
        {
            // 엉덩이 관절 자리는 골반을 따라가지만, 넓적다리 방향은 숙임을 따라가지 않는다.
            Vector3 hip = pelvis + Vector3.Lerp(hipRest - _pelvis, pelvisRot * (hipRest - _pelvis), 0.35f);
            Quaternion thigh = legBase * Q(hipFlex, X);
            Vector3 knee = hip + thigh * (kneeRest - hipRest);
            Quaternion shin = thigh * Q(-kneeBend, X);
            Vector3 ankle = knee + shin * (ankleRest - kneeRest);
            Quaternion foot = shin * Q(kneeBend - hipFlex + ankleBend, X);

            Tube(hip, knee, thigh, 5, 44f, 36f, 6f, 9, Part.Leg);
            Tube(knee, ankle, shin, 5, 38f, 29f, 8f, 9, Part.Leg);
            int start = _writer.Count;
            Ellipsoid(ankle + foot * new Vector3(0f, 36f * _s, -26f * _s), foot, new Vector3(30f, 62f, 20f) * _s, 5, 8, Part.Foot);
            _footStart = Mathf.Min(_footStart, start);
            _footEnd = Mathf.Max(_footEnd, _writer.Count);
        }

        // a에서 b로 가는 관. 고리마다 반지름이 ra → rb로 줄고 가운데가 bulge만큼 부푼다. 양 끝은 막는다.
        private void Tube(Vector3 a, Vector3 b, Quaternion rot, int rings, float raPx, float rbPx, float bulgePx, int sides, Part part)
        {
            Vector3 axis = b - a;
            float length = axis.magnitude;
            Vector3 dir = length > 1e-5f ? axis / length : rot * -Z;
            Vector3 e1 = rot * X;
            e1 -= dir * Vector3.Dot(e1, dir);
            if (e1.sqrMagnitude < 1e-6f) e1 = rot * Y - dir * Vector3.Dot(rot * Y, dir);
            e1.Normalize();
            Vector3 e2 = Vector3.Cross(dir, e1);
            int first = _writer.Count;
            for (int i = 0; i < rings; i++)
            {
                float t = rings == 1 ? 0f : i / (float)(rings - 1);
                float radius = (Mathf.Lerp(raPx, rbPx, t) + bulgePx * Mathf.Sin(Mathf.PI * t)) * _s;
                Vector3 center = a + axis * t;
                for (int j = 0; j < sides; j++)
                {
                    float angle = j * Mathf.PI * 2f / sides;
                    Vector3 n = e1 * Mathf.Cos(angle) + e2 * Mathf.Sin(angle);
                    _writer.V(center + n * radius, n, part);
                }
            }
            int start = _writer.V(a - dir * raPx * _s * 0.55f, -dir, part);
            int end = _writer.V(b + dir * rbPx * _s * 0.55f, dir, part);
            if (!_writer.Topology) return;
            for (int i = 0; i + 1 < rings; i++) Quads(first + i * sides, first + (i + 1) * sides, sides);
            Fan(start, first, sides, true);
            Fan(end, first + (rings - 1) * sides, sides, false);
        }

        // 위아래(z)가 극인 타원체
        private void Ellipsoid(Vector3 center, Quaternion rot, Vector3 radii, int lat, int lon, Part part)
        {
            int top = _writer.V(center + rot * new Vector3(0f, 0f, radii.z), rot * Z, part);
            int first = _writer.Count;
            for (int i = 1; i < lat; i++)
            {
                float theta = Mathf.PI * i / lat;
                float st = Mathf.Sin(theta), ct = Mathf.Cos(theta);
                for (int j = 0; j < lon; j++)
                {
                    float phi = Mathf.PI * 2f * j / lon;
                    float cp = Mathf.Cos(phi), sp = Mathf.Sin(phi);
                    var local = new Vector3(st * cp * radii.x, st * sp * radii.y, ct * radii.z);
                    var normal = new Vector3(st * cp / radii.x, st * sp / radii.y, ct / radii.z);
                    _writer.V(center + rot * local, (rot * normal).normalized, part);
                }
            }
            int bottom = _writer.V(center + rot * new Vector3(0f, 0f, -radii.z), rot * -Z, part);
            if (!_writer.Topology) return;
            Fan(top, first, lon, false);
            for (int i = 0; i + 2 < lat; i++) Quads(first + i * lon, first + (i + 1) * lon, lon);
            Fan(bottom, first + (lat - 2) * lon, lon, true);
        }

        private void Quads(int ringA, int ringB, int sides)
        {
            for (int j = 0; j < sides; j++)
            {
                int k = (j + 1) % sides;
                _writer.Tri(ringA + j, ringB + j, ringB + k);
                _writer.Tri(ringA + j, ringB + k, ringA + k);
            }
        }

        private void Fan(int pole, int ring, int sides, bool flip)
        {
            for (int j = 0; j < sides; j++)
            {
                int k = (j + 1) % sides;
                if (flip) _writer.Tri(pole, ring + k, ring + j);
                else _writer.Tri(pole, ring + j, ring + k);
            }
        }

        // 정점을 차례로 적는다. 처음 한 번은 배열을 늘려 가며 삼각형과 부위도 적는다.
        private sealed class Writer
        {
            public Vector3[] P = new Vector3[256];
            public Vector3[] N = new Vector3[256];
            public readonly List<byte> Parts = new();
            public readonly List<int> Tris = new();
            public int Count;
            public bool Topology { get; private set; }

            public void Begin(bool topology, Vector3[] positions, Vector3[] normals)
            {
                Topology = topology;
                Count = 0;
                if (topology)
                {
                    Parts.Clear();
                    Tris.Clear();
                    return;
                }
                P = positions;
                N = normals;
            }

            public int V(Vector3 p, Vector3 n, Part part)
            {
                if (Topology)
                {
                    if (Count >= P.Length)
                    {
                        System.Array.Resize(ref P, P.Length * 2);
                        System.Array.Resize(ref N, N.Length * 2);
                    }
                    Parts.Add((byte)part);
                }
                else if (Count >= P.Length) return Count++;
                P[Count] = p;
                N[Count] = n;
                return Count++;
            }

            public void Tri(int a, int b, int c)
            {
                Tris.Add(a);
                Tris.Add(b);
                Tris.Add(c);
            }
        }

        #endregion
    }
}
