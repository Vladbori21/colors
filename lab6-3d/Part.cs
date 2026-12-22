using System;
using System.Collections.Generic;

namespace Lab6
{
    public class Part
    {
        public int N, M;
        public double Rout, Rin, RHole, Dx, Dy, H, Twist, Taper;

        public List<double[]> Vertices = new List<double[]>();
        public List<int[]> Triangles = new List<int[]>();
        public List<int[]> Edges = new List<int[]>();

        private List<double[]> face = new List<double[]>();

        public int V { get { return Vertices.Count; } }
        public int E { get { return Edges.Count; } }
        public int F { get { return Triangles.Count; } }
        public int Euler { get { return V - E + F; } }

        public void Build(int seed)
        {
            Vertices.Clear();
            Triangles.Clear();
            Edges.Clear();
            face.Clear();

            MakeParameters(seed);
            MakeVertices();
            MakeWalls();
            MakeCaps();
            MakeEdges();
        }

        private void MakeParameters(int seed)
        {
            Random rnd = new Random(seed);
            N = rnd.Next(5, 9);
            M = rnd.Next(3, 7);
            Rout = 100;
            Rin = rnd.Next(55, 76);
            RHole = Rin * (0.3 + 0.25 * rnd.NextDouble());

            double free = DistanceToStar() - RHole;
            double shift = free * 0.8 * rnd.NextDouble();
            double angle = rnd.NextDouble() * 2 * Math.PI;
            Dx = shift * Math.Cos(angle);
            Dy = shift * Math.Sin(angle);

            H = rnd.Next(40, 81);
            Twist = 15 + 30 * rnd.NextDouble();
            Taper = 0.75 + 0.2 * rnd.NextDouble();
        }

        private double[] StarPoint(int i)
        {
            double angle = 2 * Math.PI * i / (2 * N);
            double r = (i % 2 == 0) ? Rout : Rin;
            return new double[] { r * Math.Cos(angle), r * Math.Sin(angle) };
        }

        private double DistanceToStar()
        {
            double best = double.MaxValue;
            for (int i = 0; i < 2 * N; i++)
            {
                double[] a = StarPoint(i);
                double[] b = StarPoint((i + 1) % (2 * N));
                double dx = b[0] - a[0];
                double dy = b[1] - a[1];
                double t = -(a[0] * dx + a[1] * dy) / (dx * dx + dy * dy);
                t = Math.Max(0, Math.Min(1, t));
                double px = a[0] + t * dx;
                double py = a[1] + t * dy;
                best = Math.Min(best, Math.Sqrt(px * px + py * py));
            }
            return best;
        }

        private void MakeVertices()
        {
            for (int i = 0; i < 2 * N; i++)
            {
                face.Add(StarPoint(i));
            }
            for (int j = 0; j < M; j++)
            {
                double angle = 2 * Math.PI * j / M;
                face.Add(new double[] { Dx + RHole * Math.Cos(angle), Dy + RHole * Math.Sin(angle) });
            }

            foreach (double[] p in face)
            {
                Vertices.Add(new double[] { p[0], p[1], 0, 1 });
            }

            double a = Twist * Math.PI / 180;
            foreach (double[] p in face)
            {
                double sx = p[0] * Taper;
                double sy = p[1] * Taper;
                double x = sx * Math.Cos(a) - sy * Math.Sin(a);
                double y = sx * Math.Sin(a) + sy * Math.Cos(a);
                Vertices.Add(new double[] { x, y, H, 1 });
            }
        }

        private void AddTriangle(int a, int b, int c)
        {
            Triangles.Add(new int[] { a, b, c });
        }

        private void MakeWalls()
        {
            int outer = 2 * N;
            int n = outer + M;

            for (int i = 0; i < outer; i++)
            {
                int a = i;
                int b = (i + 1) % outer;
                AddTriangle(a, b, n + b);
                AddTriangle(a, n + b, n + a);
            }

            for (int j = 0; j < M; j++)
            {
                int a = outer + j;
                int b = outer + (j + 1) % M;
                AddTriangle(a, n + b, b);
                AddTriangle(a, n + a, n + b);
            }
        }

        private void MakeCaps()
        {
            int n = 2 * N + M;
            List<int[]> cap = Triangulate();
            foreach (int[] t in cap)
            {
                AddTriangle(t[0], t[2], t[1]);
                AddTriangle(n + t[0], n + t[1], n + t[2]);
            }
        }

        private void MakeEdges()
        {
            foreach (int[] t in Triangles)
            {
                AddEdge(t[0], t[1]);
                AddEdge(t[1], t[2]);
                AddEdge(t[2], t[0]);
            }
        }

        private void AddEdge(int a, int b)
        {
            int lo = Math.Min(a, b);
            int hi = Math.Max(a, b);
            foreach (int[] e in Edges)
            {
                if (e[0] == lo && e[1] == hi)
                {
                    return;
                }
            }
            Edges.Add(new int[] { lo, hi });
        }

        private double Cross2(int a, int b, int c)
        {
            return (face[b][0] - face[a][0]) * (face[c][1] - face[a][1])
                 - (face[b][1] - face[a][1]) * (face[c][0] - face[a][0]);
        }

        private bool SegmentsCross(int a, int b, int c, int d)
        {
            return Cross2(a, b, c) * Cross2(a, b, d) < 0 && Cross2(c, d, a) * Cross2(c, d, b) < 0;
        }

        private bool BridgeIsGood(int a, int b)
        {
            int outer = 2 * N;
            for (int i = 0; i < outer; i++)
            {
                int j = (i + 1) % outer;
                if (i != a && j != a && SegmentsCross(a, b, i, j))
                {
                    return false;
                }
            }
            for (int i = 0; i < M; i++)
            {
                int p = outer + i;
                int q = outer + (i + 1) % M;
                if (p != b && q != b && SegmentsCross(a, b, p, q))
                {
                    return false;
                }
            }
            return true;
        }

        private List<int> MakePolygonWithBridge()
        {
            int outer = 2 * N;
            int bestA = -1;
            int bestB = -1;
            double bestLen = double.MaxValue;

            for (int a = 0; a < outer; a++)
            {
                for (int b = outer; b < outer + M; b++)
                {
                    if (!BridgeIsGood(a, b))
                    {
                        continue;
                    }
                    double dx = face[a][0] - face[b][0];
                    double dy = face[a][1] - face[b][1];
                    if (dx * dx + dy * dy < bestLen)
                    {
                        bestLen = dx * dx + dy * dy;
                        bestA = a;
                        bestB = b;
                    }
                }
            }

            List<int> polygon = new List<int>();
            for (int i = 0; i < outer; i++)
            {
                polygon.Add(i);
                if (i == bestA)
                {
                    for (int k = 0; k < M; k++)
                    {
                        polygon.Add(outer + ((bestB - outer) - k + M) % M);
                    }
                    polygon.Add(bestB);
                    polygon.Add(bestA);
                }
            }
            return polygon;
        }

        private bool PointInTriangle(int q, int a, int b, int c)
        {
            if (q == a || q == b || q == c)
            {
                return false;
            }
            return Cross2(a, b, q) >= -1e-9 && Cross2(b, c, q) >= -1e-9 && Cross2(c, a, q) >= -1e-9;
        }

        private List<int[]> Triangulate()
        {
            List<int> polygon = MakePolygonWithBridge();
            List<int[]> result = new List<int[]>();

            while (polygon.Count > 3)
            {
                bool found = false;
                for (int i = 0; i < polygon.Count && !found; i++)
                {
                    int prev = polygon[(i + polygon.Count - 1) % polygon.Count];
                    int cur = polygon[i];
                    int next = polygon[(i + 1) % polygon.Count];

                    if (Cross2(prev, cur, next) <= 1e-9)
                    {
                        continue;
                    }

                    bool empty = true;
                    foreach (int q in polygon)
                    {
                        if (PointInTriangle(q, prev, cur, next))
                        {
                            empty = false;
                            break;
                        }
                    }

                    if (empty)
                    {
                        result.Add(new int[] { prev, cur, next });
                        polygon.RemoveAt(i);
                        found = true;
                    }
                }
                if (!found)
                {
                    break;
                }
            }

            if (polygon.Count == 3)
            {
                result.Add(new int[] { polygon[0], polygon[1], polygon[2] });
            }
            return result;
        }
    }
}
