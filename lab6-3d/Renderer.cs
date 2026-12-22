using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Lab6
{
    public static class Renderer
    {
        private static Font font = new Font("Arial", 8);

        public static void DrawPerspective(Graphics g, Rectangle r, Scene scene, Camera cam)
        {
            int w = r.Width;
            int h = r.Height;
            if (w < 10 || h < 10)
            {
                return;
            }

            int[] colors = new int[w * h];
            double[] depth = new double[w * h];
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = Color.WhiteSmoke.ToArgb();
                depth[i] = double.MaxValue;
            }

            Matrix4 view = Matrix4.LookAt(cam.Eye(), cam.Target, new double[] { 0, 1, 0 });
            Matrix4 proj = Matrix4.Perspective(cam.Fov, (double)w / h, 1, 3000);
            Matrix4 pv = Matrix4.Mul(proj, view);
            Matrix4 pvm = Matrix4.Mul(pv, scene.Model);

            Part part = scene.Part;
            List<double[]> world = scene.WorldVertices();
            double[][] screen = new double[part.V][];

            for (int i = 0; i < part.V; i++)
            {
                double[] clip = pvm.Apply(part.Vertices[i]);
                if (clip[3] <= 1)
                {
                    continue;
                }
                double ndcX = clip[0] / clip[3];
                double ndcY = clip[1] / clip[3];
                double ndcZ = clip[2] / clip[3];
                screen[i] = new double[] { (ndcX + 1) / 2 * w, (1 - ndcY) / 2 * h, ndcZ };
            }

            double[] eye = cam.Eye();
            bool mirrored = scene.IsMirrored();

            foreach (int[] t in part.Triangles)
            {
                double[] s0 = screen[t[0]];
                double[] s1 = screen[t[1]];
                double[] s2 = screen[t[2]];
                if (s0 == null || s1 == null || s2 == null)
                {
                    continue;
                }

                double[] a = world[t[0]];
                double[] b = world[t[1]];
                double[] c = world[t[2]];

                double[] normal = TriangleNormal(a, b, c, mirrored);

                if (Vec.Dot(normal, Vec.Sub(eye, a)) <= 0)
                {
                    continue;
                }

                int color = Shade(scene, a, b, c, normal);

                FillTriangle(colors, depth, w, h, s0, s1, s2, color);
            }

            DrawBuffer(g, colors, r.X, r.Y, w, h);

            DrawAxes(g, r, pv);

            Pen pen = new Pen(Color.Red, 2);
            pen.DashStyle = DashStyle.Dash;
            DrawLine3D(g, r, pv, scene.P1, scene.P2, pen);
            pen.Dispose();

            g.DrawRectangle(Pens.Gray, r.X, r.Y, w - 1, h - 1);
            g.DrawString("Перспектива", font, Brushes.Black, r.X + 5, r.Y + 5);
        }

        private static void FillTriangle(int[] colors, double[] depth, int w, int h,
            double[] p0, double[] p1, double[] p2, int color)
        {
            double area = EdgeFunction(p0, p1, p2[0], p2[1]);
            if (Math.Abs(area) < 1e-9)
            {
                return;
            }

            int minX = Math.Max(0, (int)Math.Min(p0[0], Math.Min(p1[0], p2[0])));
            int maxX = Math.Min(w - 1, (int)Math.Max(p0[0], Math.Max(p1[0], p2[0])) + 1);
            int minY = Math.Max(0, (int)Math.Min(p0[1], Math.Min(p1[1], p2[1])));
            int maxY = Math.Min(h - 1, (int)Math.Max(p0[1], Math.Max(p1[1], p2[1])) + 1);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    double px = x + 0.5;
                    double py = y + 0.5;
                    double l0 = EdgeFunction(p1, p2, px, py) / area;
                    double l1 = EdgeFunction(p2, p0, px, py) / area;
                    double l2 = EdgeFunction(p0, p1, px, py) / area;
                    if (l0 < 0 || l1 < 0 || l2 < 0)
                    {
                        continue;
                    }

                    double z = l0 * p0[2] + l1 * p1[2] + l2 * p2[2];
                    int index = y * w + x;
                    if (z < depth[index])
                    {
                        depth[index] = z;
                        colors[index] = color;
                    }
                }
            }
        }

        private static double EdgeFunction(double[] a, double[] b, double px, double py)
        {
            return (b[0] - a[0]) * (py - a[1]) - (b[1] - a[1]) * (px - a[0]);
        }

        private static bool ToScreen(Rectangle r, Matrix4 pv, double[] p, out float x, out float y)
        {
            double[] clip = pv.Apply(new double[] { p[0], p[1], p[2], 1 });
            x = 0;
            y = 0;
            if (clip[3] <= 1)
            {
                return false;
            }
            x = (float)(r.X + (clip[0] / clip[3] + 1) / 2 * r.Width);
            y = (float)(r.Y + (1 - clip[1] / clip[3]) / 2 * r.Height);
            return true;
        }

        private static void DrawLine3D(Graphics g, Rectangle r, Matrix4 pv, double[] a, double[] b, Pen pen)
        {
            float x1, y1, x2, y2;
            if (ToScreen(r, pv, a, out x1, out y1) && ToScreen(r, pv, b, out x2, out y2))
            {
                g.DrawLine(pen, x1, y1, x2, y2);
            }
        }

        private static void DrawAxes(Graphics g, Rectangle r, Matrix4 pv)
        {
            double[] origin = new double[] { 0, 0, 0 };
            double[][] ends =
            {
                new double[] { 150, 0, 0 },
                new double[] { 0, 150, 0 },
                new double[] { 0, 0, 150 }
            };
            Color[] colors = { Color.Red, Color.Green, Color.Blue };
            string[] names = { "X", "Y", "Z" };

            for (int i = 0; i < 3; i++)
            {
                Pen pen = new Pen(colors[i], 2);
                DrawLine3D(g, r, pv, origin, ends[i], pen);
                pen.Dispose();

                float x, y;
                if (ToScreen(r, pv, ends[i], out x, out y))
                {
                    Brush brush = new SolidBrush(colors[i]);
                    g.DrawString(names[i], font, brush, x + 3, y - 6);
                    brush.Dispose();
                }
            }
        }

        public static void DrawOrtho(Graphics g, Rectangle r, Scene scene, int plane)
        {
            string[] titles = { "Спереди (Oxy)", "Сверху (Oxz)", "Сбоку (Oyz)" };
            string[] hNames = { "X", "X", "Y" };
            string[] vNames = { "Y", "Z", "Z" };

            List<double[]> world = scene.WorldVertices();
            List<double[]> points = new List<double[]>();
            foreach (double[] p in world)
            {
                points.Add(Project(p, plane));
            }
            double[] axis1 = Project(scene.P1, plane);
            double[] axis2 = Project(scene.P2, plane);

            double minH = 0, maxH = 0, minV = 0, maxV = 0;
            List<double[]> all = new List<double[]>(points);
            all.Add(axis1);
            all.Add(axis2);
            foreach (double[] p in all)
            {
                minH = Math.Min(minH, p[0]);
                maxH = Math.Max(maxH, p[0]);
                minV = Math.Min(minV, p[1]);
                maxV = Math.Max(maxV, p[1]);
            }

            double scale = Math.Min((r.Width - 30) / (maxH - minH), (r.Height - 30) / (maxV - minV));
            double offsetX = r.X + r.Width / 2.0 - (minH + maxH) / 2 * scale;
            double offsetY = r.Y + r.Height / 2.0 + (minV + maxV) / 2 * scale;

            double step = 50;
            Pen gridPen = new Pen(Color.Gainsboro);
            for (double x = Math.Ceiling(minH / step) * step; x <= maxH; x += step)
            {
                g.DrawLine(gridPen, Map(x, minV, offsetX, offsetY, scale), Map(x, maxV, offsetX, offsetY, scale));
                g.DrawString(x.ToString("0"), font, Brushes.Gray, Map(x, minV, offsetX, offsetY, scale));
            }
            for (double y = Math.Ceiling(minV / step) * step; y <= maxV; y += step)
            {
                g.DrawLine(gridPen, Map(minH, y, offsetX, offsetY, scale), Map(maxH, y, offsetX, offsetY, scale));
                g.DrawString(y.ToString("0"), font, Brushes.Gray, Map(minH, y, offsetX, offsetY, scale));
            }
            gridPen.Dispose();

            Pen axisH = new Pen(Color.Red, 2);
            Pen axisV = new Pen(Color.Green, 2);
            PointF hEnd = Map(maxH, 0, offsetX, offsetY, scale);
            PointF vEnd = Map(0, maxV, offsetX, offsetY, scale);
            g.DrawLine(axisH, Map(minH, 0, offsetX, offsetY, scale), hEnd);
            g.DrawLine(axisV, Map(0, minV, offsetX, offsetY, scale), vEnd);
            g.DrawString(hNames[plane], font, Brushes.Red, hEnd.X - 12, hEnd.Y - 16);
            g.DrawString(vNames[plane], font, Brushes.Green, vEnd.X + 4, vEnd.Y);
            axisH.Dispose();
            axisV.Dispose();

            int[] colors = new int[r.Width * r.Height];
            double[] depth = new double[r.Width * r.Height];
            for (int i = 0; i < depth.Length; i++)
            {
                depth[i] = double.MaxValue;
            }

            bool mirrored = scene.IsMirrored();
            foreach (int[] t in scene.Part.Triangles)
            {
                double[] va = world[t[0]];
                double[] vb = world[t[1]];
                double[] vc = world[t[2]];

                double[] normal = TriangleNormal(va, vb, vc, mirrored);
                int color = Shade(scene, va, vb, vc, normal);

                double[] s0 = OrthoPoint(va, plane, offsetX - r.X, offsetY - r.Y, scale);
                double[] s1 = OrthoPoint(vb, plane, offsetX - r.X, offsetY - r.Y, scale);
                double[] s2 = OrthoPoint(vc, plane, offsetX - r.X, offsetY - r.Y, scale);
                FillTriangle(colors, depth, r.Width, r.Height, s0, s1, s2, color);
            }
            DrawBuffer(g, colors, r.X, r.Y, r.Width, r.Height);

            Pen dashed = new Pen(Color.Red, 2);
            dashed.DashStyle = DashStyle.Dash;
            g.DrawLine(dashed, Map(axis1[0], axis1[1], offsetX, offsetY, scale), Map(axis2[0], axis2[1], offsetX, offsetY, scale));
            dashed.Dispose();

            g.DrawRectangle(Pens.Gray, r.X, r.Y, r.Width - 1, r.Height - 1);
            g.DrawString(titles[plane], font, Brushes.Black, r.X + 5, r.Y + 5);
        }

        private static double[] TriangleNormal(double[] a, double[] b, double[] c, bool mirrored)
        {
            double[] normal = Vec.Normalize(Vec.Cross(Vec.Sub(b, a), Vec.Sub(c, a)));
            if (mirrored)
            {
                normal = new double[] { -normal[0], -normal[1], -normal[2] };
            }
            return normal;
        }

        private static int Shade(Scene scene, double[] a, double[] b, double[] c, double[] normal)
        {
            double[] center = new double[]
            {
                (a[0] + b[0] + c[0]) / 3,
                (a[1] + b[1] + c[1]) / 3,
                (a[2] + b[2] + c[2]) / 3
            };
            double[] toLight = Vec.Normalize(Vec.Sub(scene.Light, center));
            double diffuse = Math.Max(0, Vec.Dot(normal, toLight));
            double k = 0.15 + 0.85 * diffuse;
            return Color.FromArgb((int)(90 * k), (int)(150 * k), (int)(220 * k)).ToArgb();
        }

        private static void DrawBuffer(Graphics g, int[] colors, int x, int y, int w, int h)
        {
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(colors, 0, data.Scan0, colors.Length);
            bmp.UnlockBits(data);
            g.DrawImage(bmp, x, y, w, h);
            bmp.Dispose();
        }

        private static double[] OrthoPoint(double[] p, int plane, double offsetX, double offsetY, double scale)
        {
            double[] flat = Project(p, plane);
            double depth;
            if (plane == 0)
            {
                depth = -p[2];
            }
            else if (plane == 1)
            {
                depth = p[1];
            }
            else
            {
                depth = -p[0];
            }
            return new double[] { offsetX + flat[0] * scale, offsetY - flat[1] * scale, depth };
        }

        private static double[] Project(double[] p, int plane)
        {
            if (plane == 0)
            {
                return new double[] { p[0], p[1] };
            }
            if (plane == 1)
            {
                return new double[] { p[0], p[2] };
            }
            return new double[] { p[1], p[2] };
        }

        private static PointF Map(double h, double v, double offsetX, double offsetY, double scale)
        {
            return new PointF((float)(offsetX + h * scale), (float)(offsetY - v * scale));
        }
    }
}
