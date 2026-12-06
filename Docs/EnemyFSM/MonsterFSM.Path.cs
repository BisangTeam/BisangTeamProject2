using System.Collections.Generic;
using Hyunwoo.ClaudeGame;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Jun.Enemies
{
    // 07의 길찾기와 걷기.
    // 맵은 바닥 타일맵의 칸들이다. 07은 칸에서 칸으로 상하좌우로만 움직이고, 길은 너비 우선 탐색(BFS)으로 찾는다.
    // NavMesh는 쓰지 않는다.
    public sealed partial class MonsterFSM
    {
        private static readonly Vector3Int[] Directions =
            { Vector3Int.right, Vector3Int.up, Vector3Int.left, Vector3Int.down };
        private const float BodyRadius = 0.16f; // 07 몸의 반지름 (칸)

        private readonly List<Vector2> path = new();                           // 앞으로 지나갈 점들. path[0]이 바로 다음 점
        private readonly List<Vector3Int> reached = new();                     // 마지막 Flood로 찾은, 갈 수 있는 칸들 (가까운 순)
        private readonly Dictionary<Vector3Int, Vector3Int> cameFrom = new();  // 칸 → 그 칸에 오기 바로 전 칸
        private readonly Queue<Vector3Int> frontier = new();                   // Flood가 다음에 둘러볼 칸들
        private readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        private float nextRepath; // 쫓을 때 다음에 길을 새로 만들 시각
        private float waitUntil;  // 이 시각까지는 걷지 않고 선다

        private bool Arrived => path.Count == 0;          // 가던 길이 끝났다 (닿았거나, 막혀서 버렸다)
        private bool Waiting => Time.time < waitUntil;   // 서 있는 중
        private void Wait(float seconds) => waitUntil = Mathf.Max(waitUntil, Time.time + seconds);

        #region 목적지 정하기 (path를 채운다)

        // to까지 가는 길을 만든다. 길이 없으면 to에 가장 가까이 갈 수 있는 칸까지 간다.
        // to에 닿는 길이면 true. 마지막 점은 칸 한가운데가 아니라 to 그 자리다 (플레이어에게 닿아야 잡으니까).
        private bool GoTo(Vector2 to)
        {
            Vector3Int goal = Cell(to);
            Flood(goal);
            if (cameFrom.ContainsKey(goal))
            {
                BuildPath(goal);
                if (path.Count > 0) path[^1] = to;
                else path.Add(to); // 이미 같은 칸 안이다
                return true;
            }
            BuildPath(Nearest(to));
            return false;
        }

        // 멀리 있는 아무 칸으로. Flood는 가까운 칸부터 찾으니 reached의 뒤쪽 절반이 먼 칸들이다.
        private void GoSomewhereFar()
        {
            Flood();
            if (reached.Count < 2) return;
            BuildPath(reached[Random.Range(reached.Count / 2, reached.Count)]);
        }

        // center에서 radius 안의 아무 칸으로. 20번 뽑아도 못 찾으면 center로 간다.
        private void GoSomewhereNear(Vector2 center, float radius)
        {
            Flood();
            for (int i = 0; i < 20 && reached.Count > 1; i++)
            {
                Vector3Int cell = reached[Random.Range(1, reached.Count)];
                if (Vector2.Distance(Center(cell), center) > radius) continue;
                BuildPath(cell);
                return;
            }
            GoTo(center);
        }

        // 플레이어에게서 먼 칸으로. 아무 칸 20개를 뽑아 그중 플레이어에게서 가장 먼 칸.
        private void GoAwayFromPlayer()
        {
            Flood();
            if (reached.Count < 2) return;
            Vector3Int best = reached[^1];
            float bestDistance = -1f;
            for (int i = 0; i < 20; i++)
            {
                Vector3Int cell = reached[Random.Range(1, reached.Count)];
                float distance = Vector2.Distance(Center(cell), PlayerPosition);
                if (distance <= bestDistance) continue;
                bestDistance = distance;
                best = cell;
            }
            BuildPath(best);
        }

        #endregion

        #region 길찾기 (너비 우선 탐색)

        // 07이 서 있는 칸에서 시작해, 갈 수 있는 칸을 가까운 순으로 모두 찾는다. stopAt을 찾으면 거기서 멈춘다.
        // 결과는 reached(찾은 칸들)와 cameFrom(각 칸에 어느 칸에서 왔나)에 남는다.
        private void Flood(Vector3Int? stopAt = null)
        {
            reached.Clear();
            cameFrom.Clear();
            frontier.Clear();

            Vector3Int start = Cell(transform.position);
            reached.Add(start);
            cameFrom[start] = start;
            frontier.Enqueue(start);

            while (frontier.Count > 0)
            {
                Vector3Int cell = frontier.Dequeue();
                if (cell == stopAt) return;

                // 서 있는 칸은 한가운데가 가구에 덮여 있을 수 있어서, 그 칸에서는 지금 자리에서 잰다.
                Vector2 from = cell == start ? (Vector2)transform.position : Center(cell);

                foreach (Vector3Int direction in Directions)
                {
                    Vector3Int next = cell + direction;
                    if (cameFrom.ContainsKey(next)) continue;           // 이미 찾은 칸
                    if (!Walkable(next)) continue;                       // 바닥이 없거나 구역 밖
                    if (!CanPass(from, Center(next), out _)) continue;   // 사이를 벽·가구가 막는다 (닫힌 문은 지나갈 수 있다)

                    cameFrom[next] = cell;
                    reached.Add(next);
                    frontier.Enqueue(next);
                }
            }
        }

        // Flood 결과(cameFrom)를 end에서 거꾸로 따라가 path를 만든다.
        private void BuildPath(Vector3Int end)
        {
            path.Clear();
            if (!cameFrom.ContainsKey(end)) return;

            for (Vector3Int cell = end; cameFrom[cell] != cell; cell = cameFrom[cell])
                path.Add(Center(cell));
            path.Reverse();

            // 서 있는 자리에서 첫 점으로 곧장 못 가면(벽 모서리 따위) 먼저 지금 칸 한가운데로 간다.
            if (path.Count > 0 && !CanPass(transform.position, path[0], out _))
                path.Insert(0, Center(Cell(transform.position)));
        }

        // 마지막 Flood로 찾은 칸 가운데 to에 가장 가까운 칸
        private Vector3Int Nearest(Vector2 to)
        {
            Vector3Int best = reached[0];
            float bestDistance = float.MaxValue;
            foreach (Vector3Int cell in reached)
            {
                float distance = Vector2.Distance(Center(cell), to);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = cell;
            }
            return best;
        }

        #endregion

        #region 칸

        private Vector3Int Cell(Vector2 world) => floor.WorldToCell(world);
        private Vector2 Center(Vector3Int cell) => floor.GetCellCenterWorld(cell);

        // 07이 설 수 있는 칸: 바닥 타일이 있고, 구역 제한(AllowPoint) 안이다.
        private bool Walkable(Vector3Int cell) =>
            floor.HasTile(cell) && (AllowPoint == null || AllowPoint(Center(cell)));

        #endregion

        #region 지나갈 수 있나

        // from에서 to까지 07의 몸(반지름 BodyRadius)이 지나갈 수 있는가.
        // 07이 열 수 있는 닫힌 문은 지나갈 수 있는 것으로 치고, 그 문을 door로 돌려준다 (걸을 때 연다).
        private bool CanPass(Vector2 from, Vector2 to, out RaycastDoor2D door)
        {
            door = null;
            Vector2 delta = to - from;
            if (delta.sqrMagnitude < 0.000001f) return true;

            int count = physicsScene.CircleCast(from, BodyRadius, delta.normalized, delta.magnitude, hits, walls | blockers);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = hits[i].collider;
                if (hit.isTrigger) continue; // 트리거는 몸을 막지 않는다
                if (hit.attachedRigidbody != null && hit.attachedRigidbody == player.Body) continue; // 플레이어 몸은 막지 않는다 (쫓아가야 하니까)
                if (IsOpenableDoor(hit, out RaycastDoor2D found))
                {
                    if (door == null) door = found;
                    continue;
                }
                return false; // 벽이나 가구
            }
            return true;
        }

        // 07이 열 수 있는 닫힌 문인가: 문이고, 열고 닫을 수 있고, 아직 안 열렸고, 이야기상 잠긴 문(StoryGate)이 아니다.
        private static bool IsOpenableDoor(Collider2D hit, out RaycastDoor2D door)
        {
            if (!hit.TryGetComponent(out door)) return false;
            if (!door.isActiveAndEnabled || !door.CanToggle || door.IsOpen) return false;
            if (door.TryGetComponent(out StoryGate gate) && gate.Locked) return false;
            return true;
        }

        #endregion

        #region 걷기

        // path를 따라 한 프레임만큼 걷는다. 매 프레임 Update 끝에서 부른다.
        private void Walk()
        {
            if (Waiting || Arrived)
            {
                SetWalking(false);
                return;
            }

            Vector2 here = transform.position;
            Vector2 next = Vector2.MoveTowards(here, path[0], speed * Time.deltaTime);

            if (!CanPass(here, next, out RaycastDoor2D door))
            {
                // 길이 막혔다 (그새 가구가 밀려 왔거나). 길을 버린다. 상태가 알아서 새 길을 만든다.
                path.Clear();
                SetWalking(false);
                return;
            }
            if (door != null)
            {
                // 닫힌 문 앞: 문을 열고, 열릴 때까지 선다.
                door.SetOpen(true);
                SetWalking(false);
                return;
            }

            transform.position = new Vector3(next.x, next.y, transform.position.z);
            if (next == path[0]) path.RemoveAt(0); // 이 점에 닿았다. 다음 점으로
            SetWalking(true);
        }

        private void SetWalking(bool walking)
        {
            if (visual != null) visual.SetWalking(walking);
        }

        #endregion
    }
}
