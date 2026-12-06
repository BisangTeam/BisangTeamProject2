using System.Collections.Generic;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo.ClaudeGame;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Jun.Enemies
{
    public partial class MonsterFSM
    {
        private static readonly Vector3Int[] Directions =
            { Vector3Int.right, Vector3Int.up, Vector3Int.left, Vector3Int.down };

        private readonly List<Vector2> path = new List<Vector2>();
        private readonly List<Vector3Int> reached = new List<Vector3Int>();
        private readonly Dictionary<Vector3Int, Vector3Int> cameFrom = new Dictionary<Vector3Int, Vector3Int>();
        private readonly Queue<Vector3Int> frontier = new Queue<Vector3Int>();
        private readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        private float waitUntil;

        internal bool Arrived => path.Count == 0;
        internal bool Waiting => Time.time < waitUntil;
        internal void Wait(float seconds) => waitUntil = Mathf.Max(waitUntil, Time.time + seconds);

        internal bool GoTo(Vector2 to)
        {
            Vector3Int goal = Cell(to);
            Flood(goal);

            if (!cameFrom.ContainsKey(goal))
            {
                BuildPath(Nearest(to));
                return false;
            }

            BuildPath(goal);
            if (path.Count > 0) path[path.Count - 1] = to;
            else path.Add(to);
            return true;
        }

        internal void GoSomewhereFar()
        {
            Flood();
            if (reached.Count < 2) return;
            BuildPath(reached[Random.Range(reached.Count / 2, reached.Count)]);
        }

        internal void GoSomewhereNear(Vector2 center, float radius)
        {
            Flood();
            List<Vector3Int> near = reached.FindAll(cell => Vector2.Distance(Center(cell), center) <= radius);

            if (near.Count > 0) BuildPath(near[Random.Range(0, near.Count)]);
            else GoTo(center);
        }

        internal void GoAwayFromPlayer()
        {
            Flood();
            if (reached.Count < 2) return;

            Vector3Int best = reached[Random.Range(1, reached.Count)];
            for (int i = 0; i < 20; i++)
            {
                Vector3Int cell = reached[Random.Range(1, reached.Count)];
                if (DistanceFromPlayer(cell) > DistanceFromPlayer(best)) best = cell;
            }
            BuildPath(best);
        }

        private float DistanceFromPlayer(Vector3Int cell) => Vector2.Distance(Center(cell), PlayerPosition);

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

                Vector2 from = cell == start ? (Vector2)transform.position : Center(cell);
                foreach (Vector3Int direction in Directions)
                {
                    Vector3Int next = cell + direction;
                    if (cameFrom.ContainsKey(next) || !Walkable(next) || !CanPass(from, Center(next))) continue;

                    cameFrom[next] = cell;
                    reached.Add(next);
                    frontier.Enqueue(next);
                }
            }
        }

        private void BuildPath(Vector3Int end)
        {
            path.Clear();

            Vector3Int cell = end;
            while (cameFrom[cell] != cell)
            {
                path.Insert(0, Center(cell));
                cell = cameFrom[cell];
            }

            if (path.Count > 0 && !CanPass(transform.position, path[0]))
                path.Insert(0, Center(Cell(transform.position)));
        }

        private Vector3Int Nearest(Vector2 to)
        {
            Vector3Int best = reached[0];
            foreach (Vector3Int cell in reached)
            {
                if (Vector2.Distance(Center(cell), to) < Vector2.Distance(Center(best), to)) best = cell;
            }
            return best;
        }

        private Vector3Int Cell(Vector2 world) => floor.WorldToCell(world);
        private Vector2 Center(Vector3Int cell) => floor.GetCellCenterWorld(cell);

        private bool Walkable(Vector3Int cell) =>
            floor.HasTile(cell) && (AllowPoint == null || AllowPoint(Center(cell)));

        private bool CanPass(Vector2 from, Vector2 to) => CanPass(from, to, out _);

        private bool CanPass(Vector2 from, Vector2 to, out RaycastDoor2D door)
        {
            door = null;
            Vector2 delta = to - from;
            if (delta.sqrMagnitude < 0.000001f) return true;

            int count = physicsScene.CircleCast(from, 0.16f, delta.normalized, delta.magnitude, hits, walls | blockers);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = hits[i].collider;
                if (hit.isTrigger) continue;
                if (hit.attachedRigidbody != null && hit.attachedRigidbody == player.Body) continue;

                if (hit.TryGetComponent(out RaycastDoor2D found) && CanOpen(found))
                {
                    if (door == null) door = found;
                    continue;
                }
                return false;
            }
            return true;
        }

        private static bool CanOpen(RaycastDoor2D door)
        {
            if (!door.isActiveAndEnabled || !door.CanToggle || door.IsOpen) return false;
            return !(door.TryGetComponent(out StoryGate gate) && gate.Locked);
        }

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
                path.Clear();
                SetWalking(false);
                return;
            }

            if (door != null)
            {
                door.SetOpen(true);
                SetWalking(false);
                return;
            }

            transform.position = new Vector3(next.x, next.y, transform.position.z);
            if (next == path[0]) path.RemoveAt(0);
            SetWalking(true);
        }

        private void SetWalking(bool walking)
        {
            if (visual != null) visual.SetWalking(walking);
        }

        internal void SetNoticing(bool noticing)
        {
            if (visual != null) visual.SetNoticing(noticing);
        }
    }
}
