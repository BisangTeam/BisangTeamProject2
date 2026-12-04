using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 방마다 숨을 사물함 (2026-12-04).
    // 메인 홀 이후 방(1구역·2구역)마다 벽에 붙인 사물함을 넓이에 따라 1~3개 둔다. 이미 있는 사물함은 센다.
    // 복도·통로·중정·엘리베이터 홀·관찰창 칸은 방이 아니라서 뺀다. 화장실과 샤워실에는 청소 도구함으로 둔다.
    // 자리 고르기: 벽에 닿은 바닥 칸에서 벽에 등을 대고 방 안을 보게 세운다. 문 바로 옆, 환풍구 앞, 벽 장식·가구·기계·
    // 주울 것과 겹치거나 앞(문 열고 나올 자리)이 막힌 곳은 뺀다. 문에서 멀고 구석인 곳, 다른 사물함과 떨어진 곳을 먼저 고른다.
    // 같은 평면이면 늘 같은 자리에 선다. 손으로 옮기거나 지우면 다른 소품처럼 다음 짓기에도 그대로 남는다.
    public static partial class IntroBuilder
    {
        // 벽 면에서 사물함 가운데까지 (유닛). 손으로 놓은 사물함(103호 등)과 같다.
        private const float LockerWallGap = 0.14f;
        private static readonly float LockerHalfW = 0.44f / Mpu * 0.5f, LockerHalfD = 0.5f / Mpu * 0.5f;
        // 이보다 높이 떠 있는 것(천장등, 높은 선반)은 사물함과 겹쳐도 된다 (유닛, 1.9 m)
        private const float LockerTop = 0.9f;

        private struct Blocker
        {
            public Vector2 Center, Half;
            public float Angle;
            public bool WallOnly; // 벽 장식: 사물함 몸통과만 본다
        }

        private static void RoomHidingSpots(Ctx c, PlacementEdits edits)
        {
            Transform left = Find(c.Scene, "Left").transform;
            List<Blocker> blockers = LockerBlockers(c, left);
            var existing = new List<Vector2>();
            foreach (HidingSpot2D spot in left.GetComponentsInChildren<HidingSpot2D>(true))
                if (spot.Type == HidingSpotType.Cabinet)
                    existing.Add(spot.transform.parent != null ? spot.transform.parent.position : spot.transform.position);

            var made = new List<GameObject>();
            int rooms = 0, already = 0;
            foreach (var group in HospitalRooms.Concat(Zone2Rooms).Concat(Zone3Rooms).GroupBy(r => r.Name))
            {
                string room = group.Key;
                if (!WantsLockers(room)) continue;
                RectInt[] rects = group.Select(r => r.Area).ToArray();
                int area = rects.Sum(r => r.width * r.height);
                int want = 1 + (area >= 20 ? 1 : 0) + (area >= 50 ? 1 : 0);
                List<Vector2> inside = existing.Where(p => InRooms(rects, p)).ToList();
                int need = want - inside.Count;
                rooms++;
                if (need <= 0)
                {
                    already++;
                    continue;
                }

                bool restroom = group.First().Zone == IntroZone.Restroom;
                List<(Vector2 design, float face, float score)> spots = LockerCandidates(c, room, rects, blockers);
                int placed = 0;
                while (placed < need && spots.Count > 0)
                {
                    // 이미 선 사물함과 떨어진 곳에 점수를 더 준다
                    var best = spots
                        .Select(s => (s, gap: inside.Count == 0 ? 4f : inside.Min(p => Vector2.Distance(P(s.design.x, s.design.y), p))))
                        .Where(t => t.gap >= 1.6f)
                        .OrderByDescending(t => t.s.score + Mathf.Min(t.gap, 4f) * 0.3f)
                        .Select(t => t.s)
                        .FirstOrDefault();
                    if (best.score <= 0f) break;
                    spots.Remove(best);

                    string name = (restroom ? "Locker (청소 도구함, " : "Locker (") + room + (placed > 0 ? " " + (placed + 1) : "") + ")";
                    GameObject locker = HideLocker(c, best.design.x, best.design.y, best.face, name);
                    made.Add(locker);
                    Vector2 at = P(best.design.x, best.design.y);
                    inside.Add(at);
                    blockers.Add(new Blocker { Center = at, Half = new Vector2(LockerHalfW, LockerHalfD), Angle = best.face });
                    placed++;
                }
                if (placed < need) Report.AppendLine($"방 사물함: {room}에 {need}개 중 {placed}개만 놓았다 (빈 벽이 모자람).");
            }

            StampRoomLockers(c, edits, made);
            Report.AppendLine($"방 사물함: 방 {rooms}곳, 새로 {made.Count}개 (이미 충분한 방 {already}곳)");
        }

        private static bool WantsLockers(string room) =>
            room != WindowRoom && !room.Contains("복도") && !room.Contains("통로") && !room.Contains("중정") &&
            !room.Contains("엘리베이터") && room != "메인 홀" &&
            // 지하: 수용실(갇힌 방), 전실, 최종 설비실에는 두지 않는다
            !room.StartsWith("수용실") && !room.Contains("전실") && room != "중앙 제어 설비실";

        private static bool InRooms(RectInt[] rects, Vector2 unity)
        {
            var design = new Vector2Int(Mathf.FloorToInt(unity.x), Mathf.FloorToInt(Top + 1 - unity.y));
            return rects.Any(r => r.Contains(design));
        }

        // 벽에 닿은 바닥 칸마다 벽을 따라 세 자리를 본다. 점수: 문에서 먼 곳, 구석, 그리고 방 이름으로 정한 작은 흔들림.
        private static List<(Vector2 design, float face, float score)> LockerCandidates(Ctx c, string room, RectInt[] rects,
            List<Blocker> blockers)
        {
            var result = new List<(Vector2, float, float)>();
            Vector2Int[] doorCells = Doors.Select(d => d.Cell).ToArray();
            // 이 방에 닿은 문 (거리 점수)
            Vector2[] roomDoors = doorCells
                .Where(d => rects.Any(r => r.Contains(d + Vector2Int.up) || r.Contains(d + Vector2Int.down) ||
                                           r.Contains(d + Vector2Int.left) || r.Contains(d + Vector2Int.right)))
                .Select(d => new Vector2(d.x + 0.5f, d.y + 0.5f)).ToArray();
            (Vector2Int dir, float face)[] sides =
                { (new(0, -1), FaceS), (new(0, 1), FaceN), (new(-1, 0), FaceE), (new(1, 0), FaceW) };

            foreach (RectInt rect in rects)
            foreach (Vector2Int cell in rect.allPositionsWithin)
            {
                Vector2Int u = Cell(cell.x, cell.y);
                if (!IsFloor(c.Grid, u.x, u.y)) continue;
                if (doorCells.Any(d => Mathf.Abs(d.x - cell.x) <= 1 && Mathf.Abs(d.y - cell.y) <= 1)) continue;
                int walls = sides.Count(s => DesignWall(c.Grid, cell.x + s.dir.x, cell.y + s.dir.y));
                foreach (var (dir, face) in sides)
                {
                    if (!DesignWall(c.Grid, cell.x + dir.x, cell.y + dir.y)) continue;
                    foreach (float along in new[] { 0.5f, 0.3f, 0.7f })
                    {
                        Vector2 design = dir.x == 0
                            ? new Vector2(cell.x + along, dir.y < 0 ? cell.y + LockerWallGap : cell.y + 1f - LockerWallGap)
                            : new Vector2(dir.x < 0 ? cell.x + LockerWallGap : cell.x + 1f - LockerWallGap, cell.y + along);
                        if (!LockerFits(P(design.x, design.y), face, blockers)) continue;

                        float doorGap = roomDoors.Length == 0 ? 3f : roomDoors.Min(d => Vector2.Distance(d, design));
                        float score = 1f + Mathf.Min(doorGap, 4f) * 0.5f + (walls >= 2 ? 0.6f : 0f) + (along == 0.5f ? 0.1f : 0f) +
                                      Jitter(room, cell, face) * 0.5f;
                        result.Add((design, face, score));
                    }
                }
            }
            return result;
        }

        private static float Jitter(string room, Vector2Int cell, float face)
        {
            unchecked
            {
                int h = 17;
                foreach (char ch in room) h = h * 31 + ch;
                h = h * 31 + cell.x;
                h = h * 31 + cell.y;
                h = h * 31 + (int)face;
                h ^= h >> 13;
                h *= 0x5bd1e995;
                h ^= h >> 15;
                return (h & 0xffff) / 65535f;
            }
        }

        // 몸통이 아무것과도 겹치지 않고, 앞 0.48유닛(1 m)이 비어 있어야 한다 (들어가고 나오는 자리).
        private static bool LockerFits(Vector2 at, float face, List<Blocker> blockers)
        {
            Vector2 forward = Quaternion.Euler(0f, 0f, face) * Vector2.up;
            var bodyHalf = new Vector2(LockerHalfW + 0.02f, LockerHalfD);
            Vector2 frontCenter = at + forward * (LockerHalfD + 0.24f);
            var frontHalf = new Vector2(LockerHalfW + 0.04f, 0.24f);
            foreach (Blocker b in blockers)
            {
                if (ObbOverlap(at, bodyHalf, face, b.Center, b.Half, b.Angle)) return false;
                if (!b.WallOnly && ObbOverlap(frontCenter, frontHalf, face, b.Center, b.Half, b.Angle)) return false;
            }
            return true;
        }

        // 사물함을 막는 것들. 레벨과 손으로 놓은 오브젝트 모두 본다. 천장등은 뺀다.
        private static List<Blocker> LockerBlockers(Ctx c, Transform left)
        {
            var list = new List<Blocker>();
            bool Skip(Component t) => c.Lights != null && t.transform.IsChildOf(c.Lights);

            foreach (RaycastBox2D box in left.GetComponentsInChildren<RaycastBox2D>(false))
            {
                if (Skip(box) || box.Elevation >= LockerTop || box.Height < 0.01f) continue;
                Vector3 s = box.transform.lossyScale;
                list.Add(new Blocker
                {
                    Center = box.transform.position, Angle = box.transform.eulerAngles.z,
                    Half = new Vector2(box.Size.x * Mathf.Abs(s.x), box.Size.y * Mathf.Abs(s.y)) * 0.5f
                });
            }
            foreach (BoxCollider2D col in left.GetComponentsInChildren<BoxCollider2D>(false))
            {
                if (col.isTrigger || Skip(col)) continue;
                Vector3 s = col.transform.lossyScale;
                list.Add(new Blocker
                {
                    Center = col.transform.TransformPoint(col.offset), Angle = col.transform.eulerAngles.z,
                    Half = new Vector2(col.size.x * Mathf.Abs(s.x), col.size.y * Mathf.Abs(s.y)) * 0.5f
                });
            }
            foreach (CircleCollider2D col in left.GetComponentsInChildren<CircleCollider2D>(false))
            {
                if (col.isTrigger || Skip(col)) continue;
                float r = col.radius * Mathf.Max(Mathf.Abs(col.transform.lossyScale.x), Mathf.Abs(col.transform.lossyScale.y));
                list.Add(new Blocker { Center = col.transform.TransformPoint(col.offset), Half = new Vector2(r, r) });
            }
            foreach (RaycastMesh2D mesh in left.GetComponentsInChildren<RaycastMesh2D>(false))
            {
                if (Skip(mesh)) continue;
                float r = mesh.VertexCount > 0 ? Mathf.Clamp(mesh.BoundsRadius, 0.15f, 0.8f) : 0.35f;
                if (mesh.VertexCount > 0 && mesh.BoundsCenter.z - mesh.BoundsRadius >= LockerTop) continue;
                list.Add(new Blocker { Center = mesh.transform.position, Half = new Vector2(r, r) });
            }
            foreach (RaycastSprite2D sprite in left.GetComponentsInChildren<RaycastSprite2D>(false))
            {
                if (Skip(sprite) || sprite.Elevation >= LockerTop) continue;
                list.Add(new Blocker { Center = sprite.transform.position, Half = new Vector2(0.14f, 0.14f) });
            }
            foreach (RaycastWallDecoration2D decor in left.GetComponentsInChildren<RaycastWallDecoration2D>(false))
            {
                if (decor.Elevation >= LockerTop) continue;
                list.Add(new Blocker
                {
                    Center = decor.transform.position, Angle = decor.transform.eulerAngles.z,
                    Half = new Vector2(decor.Width * 0.5f + 0.05f, 0.1f), WallOnly = true
                });
            }
            foreach (RaycastMirror2D mirror in left.GetComponentsInChildren<RaycastMirror2D>(false))
                list.Add(new Blocker { Center = mirror.transform.position, Half = new Vector2(0.55f, 0.55f) });
            // 주울 것, 읽을 것, 장치: 손이 닿게 비워 둔다
            foreach (FacingInteractable item in left.GetComponentsInChildren<FacingInteractable>(false))
                list.Add(new Blocker { Center = item.transform.position, Half = new Vector2(0.3f, 0.3f) });
            if (c.Points != null)
                foreach (Transform point in c.Points.GetComponentsInChildren<Transform>(false))
                    if (point != c.Points)
                        list.Add(new Blocker { Center = point.position, Half = new Vector2(0.3f, 0.3f) });
            // 환풍구 입구 앞 (아직 짓기 전이라 평면 표에서 읽는다)
            foreach (var spec in VentMouthSpecs)
            {
                Vector2Int u = Cell(spec.x, spec.y);
                Vector2 n = spec.face switch { 'N' => Vector2.up, 'S' => Vector2.down, 'E' => Vector2.right, _ => Vector2.left };
                list.Add(new Blocker { Center = new Vector2(u.x + 0.5f, u.y + 0.5f) + n * 0.75f, Half = new Vector2(0.5f, 0.5f) });
            }
            return list;
        }

        // 두 직사각형(가운데, 반 크기, 각도)이 겹치는지 (분리축)
        private static bool ObbOverlap(Vector2 ca, Vector2 ha, float angleA, Vector2 cb, Vector2 hb, float angleB)
        {
            Vector2 ax = Quaternion.Euler(0f, 0f, angleA) * Vector2.right, ay = Quaternion.Euler(0f, 0f, angleA) * Vector2.up;
            Vector2 bx = Quaternion.Euler(0f, 0f, angleB) * Vector2.right, by = Quaternion.Euler(0f, 0f, angleB) * Vector2.up;
            Vector2 d = cb - ca;
            foreach (Vector2 axis in new[] { ax, ay, bx, by })
            {
                float ra = ha.x * Mathf.Abs(Vector2.Dot(ax, axis)) + ha.y * Mathf.Abs(Vector2.Dot(ay, axis));
                float rb = hb.x * Mathf.Abs(Vector2.Dot(bx, axis)) + hb.y * Mathf.Abs(Vector2.Dot(by, axis));
                if (Mathf.Abs(Vector2.Dot(d, axis)) > ra + rb) return false;
            }
            return true;
        }

        // ApplyPlacementEdits 뒤에 놓았으니 이름표와 손으로 고친 것을 여기서 따로 붙인다 (IntroBuilder.Placement.cs와 같은 규칙).
        private static void StampRoomLockers(Ctx c, PlacementEdits edits, List<GameObject> lockers)
        {
            var registry = c.Level.GetComponent<PlacedObjectRegistry>();
            if (registry == null) return;
            var keys = new List<string>(registry.Keys);
            var taken = new HashSet<string>(keys);
            foreach (GameObject locker in lockers)
            {
                Transform t = locker.transform;
                Vector3 p = t.localPosition;
                string key = "Props/" + t.name + "@" + p.x.ToString("F2", CultureInfo.InvariantCulture) + "," +
                             p.y.ToString("F2", CultureInfo.InvariantCulture);
                for (int n = 1; taken.Contains(key); n++) key = key.Split('#')[0] + "#" + n;
                taken.Add(key);
                keys.Add(key);
                var placed = locker.GetComponent<PlacedObject>();
                if (placed == null) placed = locker.AddComponent<PlacedObject>();
                placed.Stamp(key);

                if (edits.Adopted.Contains(key) || edits.Removed.Contains(key)) Object.DestroyImmediate(locker);
                else if (edits.Moved.TryGetValue(key, out var edit))
                {
                    t.localPosition = edit.position;
                    t.localEulerAngles = new Vector3(0f, 0f, edit.angle);
                    t.localScale = edit.scale;
                }
            }
            registry.SetKeys(keys);
        }
    }
}
