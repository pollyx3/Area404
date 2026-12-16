using System.Collections.Generic;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Finds a walking route on the floor between two points, around walls and pillars (A* on a small grid,
    /// checked with physics: a cell is free if a guard-sized capsule fits there and there is floor under it).
    /// Used by tests to check that a spot can be walked to.
    /// </summary>
    public static class GuardPath
    {
        const float Cell = 0.4f;
        const int MaxCells = 160; // per side: a 64 m square is plenty for one room

        /// <summary>The route from `from` to `to` (both on the floor), or null if there is none.
        /// The points are corners only: straight stretches are merged.</summary>
        public static List<Vector3> Find(Vector3 from, Vector3 to, LayerMask obstacles, LayerMask ground,
            float radius = 0.35f, float height = 1.7f, float stepHeight = 0.3f)
        {
            float floorY = to.y;
            float margin = 12f;
            float minX = Mathf.Min(from.x, to.x) - margin, minZ = Mathf.Min(from.z, to.z) - margin;
            int w = Mathf.Min(MaxCells, Mathf.CeilToInt((Mathf.Abs(from.x - to.x) + 2f * margin) / Cell) + 1);
            int h = Mathf.Min(MaxCells, Mathf.CeilToInt((Mathf.Abs(from.z - to.z) + 2f * margin) / Cell) + 1);

            Vector3 Center(int x, int z) => new Vector3(minX + x * Cell, floorY, minZ + z * Cell);
            int startX = Mathf.Clamp(Mathf.RoundToInt((from.x - minX) / Cell), 0, w - 1);
            int startZ = Mathf.Clamp(Mathf.RoundToInt((from.z - minZ) / Cell), 0, h - 1);
            int goalX = Mathf.Clamp(Mathf.RoundToInt((to.x - minX) / Cell), 0, w - 1);
            int goalZ = Mathf.Clamp(Mathf.RoundToInt((to.z - minZ) / Cell), 0, h - 1);
            int start = startZ * w + startX, goal = goalZ * w + goalX;

            // 0 = unknown, 1 = free, 2 = blocked (checked lazily: only the cells A* looks at).
            var state = new byte[w * h];
            bool Free(int i)
            {
                if (i == start || i == goal) return true;
                if (state[i] == 0)
                {
                    Vector3 p = Center(i % w, i / w);
                    bool clear = !Physics.CheckCapsule(p + Vector3.up * (stepHeight + radius), p + Vector3.up * (height - radius),
                                     radius, obstacles, QueryTriggerInteraction.Ignore)
                                 && Physics.Raycast(p + Vector3.up * stepHeight, Vector3.down, stepHeight * 2f, ground, QueryTriggerInteraction.Ignore);
                    state[i] = clear ? (byte)1 : (byte)2;
                }
                return state[i] == 1;
            }

            var cost = new float[w * h];
            var came = new int[w * h];
            var closed = new bool[w * h];
            for (int i = 0; i < cost.Length; i++) { cost[i] = float.MaxValue; came[i] = -1; }
            float Heuristic(int i) { int dx = Mathf.Abs(i % w - goalX), dz = Mathf.Abs(i / w - goalZ); return Mathf.Max(dx, dz) + 0.414f * Mathf.Min(dx, dz); }

            var open = new Heap();
            cost[start] = 0f;
            open.Push(start, Heuristic(start));
            bool found = false;
            while (open.Count > 0)
            {
                int cur = open.Pop();
                if (closed[cur]) continue;
                if (cur == goal) { found = true; break; }
                closed[cur] = true;
                int cx = cur % w, cz = cur / w;
                for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int nx = cx + dx, nz = cz + dz;
                    if (nx < 0 || nz < 0 || nx >= w || nz >= h) continue;
                    int n = nz * w + nx;
                    if (closed[n] || !Free(n)) continue;
                    // Diagonal only if both sides are free (don't cut a corner).
                    if (dx != 0 && dz != 0 && (!Free(cz * w + nx) || !Free(nz * w + cx))) continue;
                    float c = cost[cur] + (dx != 0 && dz != 0 ? 1.414f : 1f);
                    if (c >= cost[n]) continue;
                    cost[n] = c;
                    came[n] = cur;
                    open.Push(n, c + Heuristic(n));
                }
            }
            if (!found) return null;

            var cells = new List<Vector3>();
            for (int i = goal; i != -1 && i != start; i = came[i]) cells.Add(Center(i % w, i / w));
            cells.Reverse();
            if (cells.Count > 0) cells[cells.Count - 1] = to; else cells.Add(to);

            // Merge straight stretches: keep a corner only where the guard can't walk straight past it.
            var route = new List<Vector3>();
            Vector3 at = new Vector3(from.x, floorY, from.z);
            int k = 0;
            while (k < cells.Count)
            {
                int far = k;
                for (int j = cells.Count - 1; j > k; j--)
                    if (Clear(at, cells[j], obstacles, radius, height, stepHeight)) { far = j; break; }
                route.Add(cells[far]);
                at = cells[far];
                k = far + 1;
            }
            return route;
        }

        /// <summary>
        /// Like <see cref="Find"/>, but also works when the guard stands squeezed in a corner or partly inside
        /// furniture (e.g. next to a cafeteria bench): it first steps out to the nearest spot where it fits,
        /// without going through a wall, then takes the route from there. Used by the cafeteria guards (the lunch
        /// line, getting up from lunch, chasing the cat).
        /// </summary>
        public static List<Vector3> FindFrom(Vector3 from, Vector3 to, LayerMask obstacles, LayerMask ground,
            float radius = 0.35f, float height = 1.7f, float stepHeight = 0.3f)
        {
            var route = Find(from, to, obstacles, ground, radius, height, stepHeight);
            if (route != null) return route;
            Vector3 feet = new Vector3(from.x, to.y, from.z);
            Vector3 waist = feet + Vector3.up * 1f;
            for (float r = 0.3f; r <= 2.41f; r += 0.3f)
            {
                // Try the closest free spots first, all around.
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8f;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 p = feet + dir * r;
                    if (!Fits(p, obstacles, ground, radius, height, stepHeight)) continue;
                    // A ray that starts inside a desk doesn't hit that desk, but it does hit a wall in between.
                    if (Physics.SphereCast(waist, 0.08f, dir, out _, r, obstacles, QueryTriggerInteraction.Ignore)) continue;
                    var rest = Find(p, to, obstacles, ground, radius, height, stepHeight);
                    if (rest == null) continue;
                    rest.Insert(0, p);
                    return rest;
                }
            }
            return null;
        }

        static bool Fits(Vector3 p, LayerMask obstacles, LayerMask ground, float radius, float height, float stepHeight)
            => !Physics.CheckCapsule(p + Vector3.up * (stepHeight + radius), p + Vector3.up * (height - radius),
                   radius, obstacles, QueryTriggerInteraction.Ignore)
               && Physics.Raycast(p + Vector3.up * stepHeight, Vector3.down, stepHeight * 2f, ground, QueryTriggerInteraction.Ignore);

        static bool Clear(Vector3 a, Vector3 b, LayerMask obstacles, float radius, float height, float stepHeight)
        {
            Vector3 d = b - a;
            d.y = 0f;
            float len = d.magnitude;
            if (len < 0.01f) return true;
            Vector3 low = a + Vector3.up * (stepHeight + radius), high = a + Vector3.up * (height - radius);
            return !Physics.CapsuleCast(low, high, radius * 0.9f, d / len, len, obstacles, QueryTriggerInteraction.Ignore);
        }

        /// <summary>A small binary min-heap of cell indices by priority.</summary>
        class Heap
        {
            readonly List<(int item, float priority)> items = new List<(int, float)>();
            public int Count => items.Count;

            public void Push(int item, float priority)
            {
                items.Add((item, priority));
                int i = items.Count - 1;
                while (i > 0)
                {
                    int parent = (i - 1) / 2;
                    if (items[parent].priority <= items[i].priority) break;
                    (items[parent], items[i]) = (items[i], items[parent]);
                    i = parent;
                }
            }

            public int Pop()
            {
                int top = items[0].item;
                int last = items.Count - 1;
                items[0] = items[last];
                items.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = 2 * i + 1, r = l + 1, smallest = i;
                    if (l < items.Count && items[l].priority < items[smallest].priority) smallest = l;
                    if (r < items.Count && items[r].priority < items[smallest].priority) smallest = r;
                    if (smallest == i) break;
                    (items[smallest], items[i]) = (items[i], items[smallest]);
                    i = smallest;
                }
                return top;
            }
        }
    }
}
