using System.Collections;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // Only the section hit by 07 flexes. The original grate continues to block movement.
    // 2구역 제어실 철창 연출 (UndergroundFlow의 철창 박자를 듣는다).
    //  · 스위치를 누르면 철창 너머 복도 불이 전압이 떨어지듯 나가고 방 울림이 빠진다. 격리 처치실 등만 남아 문간의 07을 뒤에서 비춘다.
    //  · 07이 달려드는 동안 발소리가 빨라진다.
    //  · 부딪히는 순간 꺼져 있던 점검등이 충격으로 번쩍 켜져 철창에 붙은 얼굴을 비춘다. 화면이 튀고, 귀가 먹먹하고, 이명이 남고,
    //    가까이 있던 몸은 반 걸음 밀린다. 붙잡은 채 한 번 더 민다.
    //  · 놓는 순간 점검등이 터져 꺼지고, 복도 불은 07이 옆문을 치는 동안 떨면서 돌아온다.
    //  · 화면 밖 연출(ScreenBreak): 스위치를 누르면 심장 소리가 시작되고, 달려들 때 얼굴이 스친다. 부딪히면 화면 전체가 깨지고
    //    얼굴이 튀어나온다. 붙잡는 동안 장기 판 쪽에서 손이 넘어오고 얼굴이 계속 비치며, 한 번 더 밀 때 화면이 찢어지고
    //    아래 가장자리를 손이 움켜쥔다. 놓을 때 손이 화면을 긁어내려 핏자국이 남는다.
    public sealed class HorrorGrateImpact : MonoBehaviour
    {
        [SerializeField] private UndergroundFlow sequence;
        [SerializeField] private RaycastBox2D[] ironwork;
        [Tooltip("충격으로 켜지는 점검등. 처음엔 꺼 둔다")]
        [SerializeField] private RaycastLight2D revealLight;
        [Tooltip("스위치를 누르면 나가는 철창 너머 복도 등")]
        [SerializeField] private RaycastLight2D[] corridorLamps;
        [SerializeField] private Rigidbody2D playerBody;
        [SerializeField] private PlayerMove playerMove;
        [Tooltip("붙잡은 시간 가운데 언제 한 번 더 미는지 (0~1)")]
        [SerializeField, Range(0.2f, 0.9f)] private float secondShove = 0.58f;

        private FlexBeam[] beams;
        private Coroutine recoil, dip, reveal;
        private bool lampsOut;
        public float Deflection { get; private set; }

        public void Configure(UndergroundFlow chase, RaycastBox2D[] pieces, RaycastLight2D flash = null,
            RaycastLight2D[] lamps = null, Rigidbody2D body = null, PlayerMove move = null)
        {
            sequence = chase;
            ironwork = pieces;
            revealLight = flash;
            corridorLamps = lamps;
            playerBody = body;
            playerMove = move;
        }

        private void Awake()
        {
            beams = new FlexBeam[ironwork.Length];
            for (int i = 0; i < beams.Length; i++) beams[i] = new FlexBeam(ironwork[i], transform);
            if (revealLight != null) revealLight.enabled = false;
        }

        private void OnEnable()
        {
            sequence.GrateRushStarting += OnRushStarting;
            sequence.GrateCharge += OnCharge;
            sequence.GrateStruck += OnImpact;
            sequence.GrateReleased += OnReleased;
        }

        private void OnDisable()
        {
            sequence.GrateRushStarting -= OnRushStarting;
            sequence.GrateCharge -= OnCharge;
            sequence.GrateStruck -= OnImpact;
            sequence.GrateReleased -= OnReleased;
            StopAllCoroutines();
            SetLamps(true);
            if (revealLight != null) revealLight.enabled = false;
            if (recoil != null) Restore();
        }

        #region 불이 나가고, 달려들고

        private void OnRushStarting(bool first)
        {
            if (dip != null) StopCoroutine(dip);
            dip = StartCoroutine(first ? PowerDip() : LampsBackAfter(0f));
            if (first) ScreenBreak.Heart(92f, 0.4f, 1.2f);
        }

        private IEnumerator PowerDip()
        {
            Vector2 at = transform.position;
            AudioHub.Instance?.PlayAt(ProcAudio.PowerDown, at, 0.55f, 0.85f, 22f);
            ScareFx.Hush(0.05f, 0.5f);
            float[] flick = { 0.09f, 0.05f, 0.18f, 0.04f };
            for (int i = 0; i < flick.Length; i++)
            {
                SetLamps(i % 2 == 1);
                yield return new WaitForSeconds(flick[i]);
            }
            SetLamps(false);
            // 07이 잡혀 돌아가거나 연출이 끊겨도 복도가 계속 깜깜하지 않게.
            yield return new WaitForSeconds(14f);
            yield return LampsBackAfter(0f);
        }

        private IEnumerator LampsBackAfter(float seconds)
        {
            if (seconds > 0f) yield return new WaitForSeconds(seconds);
            if (!lampsOut) yield break;
            float[] flick = { 0.06f, 0.2f, 0.05f, 0.11f, 0.08f };
            for (int i = 0; i < flick.Length; i++)
            {
                SetLamps(i % 2 == 0);
                yield return new WaitForSeconds(flick[i]);
            }
            SetLamps(true);
            dip = null;
        }

        private void OnCharge()
        {
            StartCoroutine(ChargeSteps());
            ScreenBreak.Heart(150f, 0.75f, 0.35f);
            ScreenBreak.Subliminal(2, 0.5f);
        }

        private IEnumerator ChargeSteps()
        {
            var monster = sequence.GrateMonster;
            if (monster == null) yield break;
            float[] gaps = { 0.13f, 0.1f, 0.08f };
            for (int i = 0; i < gaps.Length; i++)
            {
                AudioHub.Instance?.PlayAt(ProcAudio.MonsterRun, monster.transform.position, 0.7f + 0.12f * i, 0.8f, 20f);
                yield return new WaitForSeconds(gaps[i]);
            }
        }

        #endregion

        private void OnImpact()
        {
            if (recoil != null) StopCoroutine(recoil);
            foreach (FlexBeam beam in beams) beam.ShowBent(true);
            recoil = StartCoroutine(SpringBack());

            Vector2 at = transform.position;
            AudioHub hub = AudioHub.Instance;
            if (hub != null)
            {
                hub.PlayAt(ProcAudio.Slam, at, 1f, 0.62f, 30f);
                hub.PlayAt(ProcAudio.Rattle, at, 0.9f, 0.7f, 24f);
            }
            ScareFx.Jolt(1f, 1.1f);
            ScareFx.Muffle(520f, 1.9f);
            ScareFx.Ring(0.085f, 2.4f);
            ScareFx.Flinch(playerBody, playerMove, at, 3.6f, 0.26f, 0.55f);
            if (sequence.HoldingGrate && revealLight != null)
            {
                if (reveal != null) StopCoroutine(reveal);
                reveal = StartCoroutine(RevealFlicker());
            }
            // 화면이 07의 얼굴 자리에서부터 깨지고, 그 틈으로 얼굴이 튀어나온다. 화면이 돌아오면 철창에 붙은 07이 그대로 있다.
            float takeover = ScreenBreak.Burst(ScreenBreak.ViewCenter);
            ScreenBreak.Heart(168f, 1f, 0.1f);
            if (sequence.HoldingGrate) StartCoroutine(Haunted(takeover));
        }

        // 붙잡고 있는 동안: 장기 판 쪽에서 손이 넘어오고, 얼굴이 한두 프레임씩 계속 비친다.
        private IEnumerator Haunted(float takeover)
        {
            yield return new WaitForSecondsRealtime(takeover);
            if (!sequence.HoldingGrate) yield break;
            ScreenBreak.Creep(ScreenBreak.Edge.Right, 0.52f, 0.33f, 0.45f, 3);
            ScreenBreak.Haunt(Mathf.Max(0.4f, sequence.GratePressureTime - takeover), 0.22f, 0.55f);
        }

        // 충격으로 들어온 점검등. 거의 켜져 있지만 접점이 덜컥거려 가끔 끊긴다.
        private IEnumerator RevealFlicker()
        {
            revealLight.enabled = true;
            AudioHub.Instance?.PlayAt(ProcAudio.Buzz, revealLight.transform.position, 0.45f, 1.1f, 12f);
            yield return new WaitForSeconds(0.32f);
            AudioHub.Instance?.PlayAt(ProcAudio.MonsterBreath, transform.position, 0.75f, 0.78f, 10f);
            while (sequence.HoldingGrate)
            {
                yield return new WaitForSeconds(Random.Range(0.22f, 0.55f));
                if (!sequence.HoldingGrate) break;
                revealLight.enabled = false;
                yield return new WaitForSeconds(Random.Range(0.03f, 0.07f));
                revealLight.enabled = true;
            }
            reveal = null;
        }

        private void OnReleased()
        {
            if (reveal != null) StopCoroutine(reveal);
            reveal = null;
            if (revealLight != null && revealLight.enabled)
            {
                revealLight.enabled = false;
                AudioHub.Instance?.PlayAt(ProcAudio.LightPop, revealLight.transform.position, 0.7f, 0.85f, 16f);
            }
            ScareFx.Unhush(3f);
            if (dip != null) StopCoroutine(dip);
            dip = StartCoroutine(LampsBackAfter(3.6f));
            // 철창을 놓으며 화면을 긁어내린다. 손은 물러가고 심장은 천천히 가라앉는다.
            ScreenBreak.Haunt(0f);
            ScreenBreak.Withdraw(0.25f);
            ScreenBreak.Drag(ScreenBreak.ViewCenter.x + 0.05f);
            ScreenBreak.Heart(112f, 0.5f, 2f);
            ScreenBreak.Calm(5f, 4f);
        }

        private void SetLamps(bool on)
        {
            lampsOut = !on;
            if (corridorLamps == null) return;
            foreach (RaycastLight2D lamp in corridorLamps)
                if (lamp != null) lamp.enabled = on;
        }

        private IEnumerator SpringBack()
        {
            float contact = sequence.GratePressureTime;
            float shove = contact * secondShove;
            bool shoved = false;
            for (float t = 0f; t < contact + 0.55f; t += Time.deltaTime)
            {
                if (t < contact)
                {
                    // The first impact settles, then the metal bows again under steady pressure.
                    float push = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, contact, t));
                    float shock = Mathf.Cos(t * 24f) * Mathf.Exp(-10f * t);
                    // 붙잡은 채 한 번 더 민다.
                    float again = t > shove ? Mathf.Cos((t - shove) * 26f) * Mathf.Exp(-9f * (t - shove)) * 0.5f : 0f;
                    if (!shoved && t > shove && contact > 0f)
                    {
                        shoved = true;
                        AudioHub.Instance?.PlayAt(ProcAudio.Rattle, transform.position, 1f, 0.62f, 24f);
                        AudioHub.Instance?.PlayAt(ProcAudio.ShutterSlam, transform.position, 0.7f, 0.95f, 24f);
                        ScareFx.Jolt(0.6f, 0.6f);
                        // 화면이 멈칫 찢어지고, 아래쪽 가장자리를 손이 움켜쥔다.
                        ScreenBreak.Shudder(0.16f);
                        ScreenBreak.Creep(ScreenBreak.Edge.Bottom, 0.3f, 0.28f, 0.08f, 0);
                    }
                    Deflection = 0.42f + 0.48f * push + 0.58f * shock + again;
                }
                else
                {
                    float released = t - contact;
                    float lastBend = contact > 0f ? 0.90f : 1f;
                    Deflection = lastBend * Mathf.Cos(released * 21f) * Mathf.Exp(-7f * released);
                }
                foreach (FlexBeam beam in beams) beam.SetBend(Deflection);
                yield return null;
            }
            Restore();
        }

        private void Restore()
        {
            foreach (FlexBeam beam in beams) beam.ShowBent(false);
            Deflection = 0f;
            recoil = null;
        }

        // Four textured sides along the length of each steel bar. Its ends stay welded
        // to the frame while the middle moves toward the control desk.
        private sealed class FlexBeam
        {
            private readonly RaycastBox2D box;
            private readonly RaycastMesh2D mesh;
            private readonly Vector3[] straight, offset;

            public FlexBeam(RaycastBox2D source, Transform impact)
            {
                box = source;
                mesh = source.gameObject.AddComponent<RaycastMesh2D>();
                mesh.enabled = false;
                mesh.Texture = source.FrontTexture;
                bool crossbar = source.Size.x > source.Height;
                int segments = crossbar ? 24 : 4;
                Vector3 right = source.transform.right, up = source.transform.up;
                Vector3 center = (Vector2)source.transform.position;
                center.z = source.Elevation + source.Height * 0.5f;
                Vector3 axis = crossbar ? right * source.Size.x : Vector3.forward * source.Height;
                Vector3 a = crossbar ? up * source.Size.y : right * source.Size.x;
                Vector3 b = crossbar ? Vector3.forward * source.Height : up * source.Size.y;
                Vector3[] corners = { (-a - b) * 0.5f, (a - b) * 0.5f, (a + b) * 0.5f, (-a + b) * 0.5f };
                int count = segments * 4 * 4;
                straight = new Vector3[count];
                offset = new Vector3[count];
                var uv = new Vector2[count];
                var triangles = new int[segments * 4 * 6];
                for (int segment = 0; segment < segments; segment++)
                {
                    float from = (float)segment / segments, to = (segment + 1f) / segments;
                    for (int face = 0; face < 4; face++)
                    {
                        int quad = segment * 4 + face, vertex = quad * 4, triangle = quad * 6;
                        Vector3 near = corners[face], far = corners[(face + 1) % 4];
                        Write(vertex,     near, from, 0f);
                        Write(vertex + 1, far,  from, 1f);
                        Write(vertex + 2, far,  to,   1f);
                        Write(vertex + 3, near, to,   0f);
                        triangles[triangle] = triangles[triangle + 3] = vertex;
                        triangles[triangle + 1] = vertex + 1;
                        triangles[triangle + 2] = triangles[triangle + 4] = vertex + 2;
                        triangles[triangle + 5] = vertex + 3;
                    }
                }
                mesh.Allocate(count, triangles, uv);
                mesh.BoundsCenter = center;
                mesh.BoundsRadius = source.Size.magnitude * 0.5f + 0.35f;
                mesh.MinZ = source.Elevation;
                mesh.MaxZ = source.Elevation + source.Height;

                void Write(int index, Vector3 corner, float length, float across)
                {
                    Vector3 p = center + (length - 0.5f) * axis + corner;
                    straight[index] = p;
                    uv[index] = crossbar ? new Vector2(length, across) : new Vector2(across, length);
                    float lateral = Vector2.Dot((Vector2)p - (Vector2)impact.position, impact.right);
                    float spread = Mathf.SmoothStep(1f, 0f, Mathf.Abs(lateral) / 0.53f);
                    float height = Mathf.InverseLerp(0.06f / 2.1f, 1.98f / 2.1f, p.z);
                    offset[index] = impact.up * (0.26f * spread * Mathf.Sin(height * Mathf.PI));
                }
            }

            public void SetBend(float amount)
            {
                var v = mesh.Vertices;
                for (int i = 0; i < v.Length; i++) v[i] = straight[i] + offset[i] * amount;
                for (int i = 0; i < v.Length; i += 4)
                {
                    Vector3 n = Vector3.Cross(v[i + 1] - v[i], v[i + 3] - v[i]).normalized;
                    for (int corner = 0; corner < 4; corner++) mesh.Normals[i + corner] = n;
                }
            }

            public void ShowBent(bool bent)
            {
                // 씬을 내릴 때는 철창 조각이 먼저 지워질 수 있다.
                if (box) box.enabled = !bent;
                if (mesh) mesh.enabled = bent;
            }
        }
    }
}
