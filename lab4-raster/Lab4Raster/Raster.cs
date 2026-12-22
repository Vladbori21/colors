using System;
using System.Text;

namespace Lab4Raster
{
    public interface IRasterTarget
    {
        void SetPixel(int x, int y, double intensity);
    }

    public class VirtualGrid : IRasterTarget
    {
        public readonly int Width;
        public readonly int Height;
        public readonly int OriginX;
        public readonly int OriginY;
        public long SetCount;

        double[,] cells;

        public VirtualGrid(int width, int height)
        {
            Width = width;
            Height = height;
            OriginX = width / 2;
            OriginY = height / 2;
            cells = new double[width, height];
        }

        public int MinX { get { return -OriginX; } }
        public int MaxX { get { return Width - 1 - OriginX; } }
        public int MinY { get { return -OriginY; } }
        public int MaxY { get { return Height - 1 - OriginY; } }

        public void SetPixel(int x, int y, double intensity)
        {
            int ix = x + OriginX;
            int iy = y + OriginY;
            if (ix < 0 || iy < 0 || ix >= Width || iy >= Height) return;
            if (intensity > cells[ix, iy]) cells[ix, iy] = intensity;
            SetCount++;
        }

        public double Get(int x, int y)
        {
            int ix = x + OriginX;
            int iy = y + OriginY;
            if (ix < 0 || iy < 0 || ix >= Width || iy >= Height) return 0;
            return cells[ix, iy];
        }

        public void Reset()
        {
            Array.Clear(cells, 0, cells.Length);
            SetCount = 0;
        }
    }

    public static class RasterEngine
    {
        static void Swap(ref int a, ref int b)
        {
            int t = a;
            a = b;
            b = t;
        }

        static void Put(IRasterTarget t, bool steep, int x, int y, double intensity)
        {
            if (intensity <= 0) return;
            if (steep) t.SetPixel(y, x, intensity);
            else t.SetPixel(x, y, intensity);
        }

        // Пошаговый: y = y0 + k*(x - x0), k = dy/dx. Дробная часть отбрасывается.
        public static void StepLine(int x0, int y0, int x1, int y1, IRasterTarget t)
        {
            int dx = x1 - x0;
            int dy = y1 - y0;
            if (dx == 0 && dy == 0)
            {
                t.SetPixel(x0, y0, 1);
                return;
            }
            if (Math.Abs(dx) >= Math.Abs(dy))
            {
                int step = dx > 0 ? 1 : -1;
                for (int x = x0; x != x1 + step; x += step)
                {
                    int y = y0 + (int)((double)(dy * (x - x0)) / dx);
                    t.SetPixel(x, y, 1);
                }
            }
            else
            {
                int step = dy > 0 ? 1 : -1;
                for (int y = y0; y != y1 + step; y += step)
                {
                    int x = x0 + (int)((double)(dx * (y - y0)) / dy);
                    t.SetPixel(x, y, 1);
                }
            }
        }

        // ЦДА: L = max(|dx|,|dy|) шагов, на каждом шаге смещение растёт на |dx|/L и |dy|/L.
        // Дробное смещение округляется вверх (от начала отрезка).
        public static void DDALine(int x0, int y0, int x1, int y1, IRasterTarget t)
        {
            int dx = x1 - x0;
            int dy = y1 - y0;
            int len = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (len == 0)
            {
                t.SetPixel(x0, y0, 1);
                return;
            }
            int signX = dx < 0 ? -1 : 1;
            int signY = dy < 0 ? -1 : 1;
            double stepX = (double)Math.Abs(dx) / len;
            double stepY = (double)Math.Abs(dy) / len;
            double x = 0;
            double y = 0;
            for (int i = 0; i <= len; i++)
            {
                int px = (int)Math.Ceiling(x - 0.000001);
                int py = (int)Math.Ceiling(y - 0.000001);
                t.SetPixel(x0 + signX * px, y0 + signY * py, 1);
                x += stepX;
                y += stepY;
            }
        }

        // Брезенхем: только целые числа, все 8 октантов.
        public static void BresenhamLine(int x0, int y0, int x1, int y1, IRasterTarget t)
        {
            bool steep = Math.Abs(y1 - y0) > Math.Abs(x1 - x0);
            if (steep)
            {
                Swap(ref x0, ref y0);
                Swap(ref x1, ref y1);
            }
            if (x0 > x1)
            {
                Swap(ref x0, ref x1);
                Swap(ref y0, ref y1);
            }
            int dx = x1 - x0;
            int dy = Math.Abs(y1 - y0);
            int ystep = y0 < y1 ? 1 : -1;
            int y = y0;
            int d = 2 * dy - dx;
            for (int x = x0; x <= x1; x++)
            {
                Put(t, steep, x, y, 1);
                if (d > 0)
                {
                    y += ystep;
                    d += 2 * (dy - dx);
                }
                else
                {
                    d += 2 * dy;
                }
            }
        }

        // Ву: два соседних пикселя, яркость зависит от дробной части y.
        public static void WuLine(int x0, int y0, int x1, int y1, IRasterTarget t)
        {
            bool steep = Math.Abs(y1 - y0) > Math.Abs(x1 - x0);
            if (steep)
            {
                Swap(ref x0, ref y0);
                Swap(ref x1, ref y1);
            }
            if (x0 > x1)
            {
                Swap(ref x0, ref x1);
                Swap(ref y0, ref y1);
            }
            double k = x1 == x0 ? 0 : (double)(y1 - y0) / (x1 - x0);
            double y = y0;
            for (int x = x0; x <= x1; x++)
            {
                int yi = (int)Math.Floor(y);
                double f = y - yi;
                Put(t, steep, x, yi, 1 - f);
                Put(t, steep, x, yi + 1, f);
                y += k;
            }
        }

        // Окружность Брезенхема: считаем 1/8, остальные 7 точек по симметрии.
        public static void BresenhamCircle(int cx, int cy, int r, IRasterTarget t)
        {
            if (r < 0) r = -r;
            int x = 0;
            int y = r;
            int d = 3 - 2 * r;
            while (x <= y)
            {
                t.SetPixel(cx + x, cy + y, 1);
                t.SetPixel(cx - x, cy + y, 1);
                t.SetPixel(cx + x, cy - y, 1);
                t.SetPixel(cx - x, cy - y, 1);
                t.SetPixel(cx + y, cy + x, 1);
                t.SetPixel(cx - y, cy + x, 1);
                t.SetPixel(cx + y, cy - x, 1);
                t.SetPixel(cx - y, cy - x, 1);
                if (d < 0)
                {
                    d += 4 * x + 6;
                }
                else
                {
                    d += 4 * (x - y) + 10;
                    y--;
                }
                x++;
            }
        }

        // Кастл-Питвей: цепочка шагов (a - по X, b - по X и Y) строится как алгоритм Евклида.
        public static void CastlePitteway(int x0, int y0, int x1, int y1, IRasterTarget t)
        {
            bool steep = Math.Abs(y1 - y0) > Math.Abs(x1 - x0);
            if (steep)
            {
                Swap(ref x0, ref y0);
                Swap(ref x1, ref y1);
            }
            if (x0 > x1)
            {
                Swap(ref x0, ref x1);
                Swap(ref y0, ref y1);
            }
            int dx = x1 - x0;
            int dy = Math.Abs(y1 - y0);
            int ystep = y0 < y1 ? 1 : -1;
            string word = CenterWord(BuildWord(dx, dy), dx, dy);
            int x = x0;
            int y = y0;
            Put(t, steep, x, y, 1);
            foreach (char c in word)
            {
                x++;
                if (c == 'b') y += ystep;
                Put(t, steep, x, y, 1);
            }
        }

        static string BuildWord(int dx, int dy)
        {
            if (dy == 0) return new string('a', dx);
            if (dy == dx) return new string('b', dx);
            int x = dx - dy;
            int y = dy;
            string m1 = "a";
            string m2 = "b";
            while (x != y)
            {
                if (x > y)
                {
                    x -= y;
                    m2 = m1 + Reverse(m2);
                }
                else
                {
                    y -= x;
                    m1 = m2 + Reverse(m1);
                }
            }
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < x; i++)
            {
                sb.Append(m1);
                sb.Append(m2);
            }
            return sb.ToString();
        }

        static string Reverse(string s)
        {
            char[] a = s.ToCharArray();
            Array.Reverse(a);
            return new string(a);
        }

        // Цепочка циклическая: начинаем с места, где отклонение от прямой ближе всего к середине.
        static string CenterWord(string w, int dx, int dy)
        {
            if (dx == 0) return w;
            int[] e = new int[dx + 1];
            for (int i = 0; i < dx; i++)
            {
                e[i + 1] = e[i] + (w[i] == 'b' ? dx : 0) - dy;
            }
            int lo = e[0];
            int hi = e[0];
            for (int i = 0; i < dx; i++)
            {
                if (e[i] < lo) lo = e[i];
                if (e[i] > hi) hi = e[i];
            }
            int best = 0;
            int bestD = int.MaxValue;
            for (int j = 0; j < dx; j++)
            {
                int d = Math.Abs(2 * e[j] - (lo + hi));
                if (d < bestD)
                {
                    bestD = d;
                    best = j;
                }
            }
            return w.Substring(best) + w.Substring(0, best);
        }
    }
}
