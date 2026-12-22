using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Lab4Raster
{
    public delegate void LineAlgorithm(int x0, int y0, int x1, int y1, IRasterTarget target);

    public class Series
    {
        public string Name;
        public List<double> X = new List<double>();
        public List<double> Y = new List<double>();

        public Series(string name)
        {
            Name = name;
        }
    }

    public class BenchmarkResult
    {
        public List<Series> LinesByCount = new List<Series>();
        public List<Series> LinesByLength = new List<Series>();
        public List<Series> CirclesByCount = new List<Series>();
        public List<Series> CirclesByRadius = new List<Series>();
        public string Summary = "";
    }

    public static class Benchmark
    {
        const int Half = 1000;
        const int LineCount = 100000;
        const int CircleCount = 50000;

        public static BenchmarkResult Run(Action<string> progress)
        {
            BenchmarkResult result = new BenchmarkResult();
            StringBuilder summary = new StringBuilder();
            VirtualGrid grid = new VirtualGrid(2 * Half + 48, 2 * Half + 48);
            Random rnd = new Random(2024);

            string[] names = { "Пошаговый", "ЦДА", "Брезенхем", "Ву", "Кастл-Питвей" };
            LineAlgorithm[] algos =
            {
                RasterEngine.StepLine,
                RasterEngine.DDALine,
                RasterEngine.BresenhamLine,
                RasterEngine.WuLine,
                RasterEngine.CastlePitteway
            };

            // 100 000 случайных отрезков: концы случайны, значит попадают во все 8 октантов
            int[] ax = new int[LineCount];
            int[] ay = new int[LineCount];
            int[] bx = new int[LineCount];
            int[] by = new int[LineCount];
            for (int k = 0; k < LineCount; k++)
            {
                ax[k] = rnd.Next(-Half, Half + 1);
                ay[k] = rnd.Next(-Half, Half + 1);
                bx[k] = rnd.Next(-Half, Half + 1);
                by[k] = rnd.Next(-Half, Half + 1);
            }

            // прогрев: первый запуск включает JIT-компиляцию, её в замер брать нельзя
            progress("Прогрев...");
            for (int i = 0; i < algos.Length; i++)
            {
                for (int k = 0; k < 2000; k++)
                {
                    algos[i](ax[k], ay[k], bx[k], by[k], grid);
                }
            }
            for (int k = 0; k < 2000; k++)
            {
                RasterEngine.BresenhamCircle(0, 0, 100 + k % 500, grid);
            }

            summary.AppendLine("ОТРЕЗКИ: " + LineCount + " случайных отрезков во всех октантах");
            for (int i = 0; i < algos.Length; i++)
            {
                progress("Отрезки: " + names[i] + "...");
                grid.Reset();
                Series s = new Series(names[i]);
                Stopwatch sw = Stopwatch.StartNew();
                for (int k = 0; k < LineCount; k++)
                {
                    algos[i](ax[k], ay[k], bx[k], by[k], grid);
                    if ((k + 1) % 10000 == 0)
                    {
                        s.X.Add(k + 1);
                        s.Y.Add(sw.Elapsed.TotalMilliseconds);
                    }
                }
                sw.Stop();
                result.LinesByCount.Add(s);
                double ms = sw.Elapsed.TotalMilliseconds;
                summary.AppendLine("  " + names[i] + ": " + ms.ToString("0.0") + " мс, пикселей: " + grid.SetCount + ", " + (ms * 1e6 / grid.SetCount).ToString("0.00") + " нс на пиксель");
            }

            // «солнце»: отрезки одной длины из центра под случайными углами
            int[] lengths = { 100, 200, 300, 400, 500, 600, 700, 800, 900, 1000 };
            int perLength = 10000;
            double[] angles = new double[perLength];
            for (int k = 0; k < perLength; k++)
            {
                angles[k] = rnd.NextDouble() * 2 * Math.PI;
            }
            int[][] ex = new int[lengths.Length][];
            int[][] ey = new int[lengths.Length][];
            for (int li = 0; li < lengths.Length; li++)
            {
                ex[li] = new int[perLength];
                ey[li] = new int[perLength];
                for (int k = 0; k < perLength; k++)
                {
                    ex[li][k] = (int)Math.Round(lengths[li] * Math.Cos(angles[k]));
                    ey[li][k] = (int)Math.Round(lengths[li] * Math.Sin(angles[k]));
                }
            }
            summary.AppendLine();
            summary.AppendLine("ВЕЕР ИЗ ЦЕНТРА: " + perLength + " отрезков одной длины, длина от 100 до 1000");
            for (int i = 0; i < algos.Length; i++)
            {
                progress("Длина отрезков: " + names[i] + "...");
                Series s = new Series(names[i]);
                for (int li = 0; li < lengths.Length; li++)
                {
                    grid.Reset();
                    Stopwatch sw = Stopwatch.StartNew();
                    for (int k = 0; k < perLength; k++)
                    {
                        algos[i](0, 0, ex[li][k], ey[li][k], grid);
                    }
                    sw.Stop();
                    s.X.Add(lengths[li]);
                    s.Y.Add(sw.Elapsed.TotalMilliseconds);
                }
                result.LinesByLength.Add(s);
                summary.AppendLine("  " + names[i] + ": длина 1000 -> " + s.Y[s.Y.Count - 1].ToString("0.0") + " мс");
            }

            // 50 000 окружностей, радиус от 1 до 900
            int[] cx = new int[CircleCount];
            int[] cy = new int[CircleCount];
            int[] cr = new int[CircleCount];
            for (int k = 0; k < CircleCount; k++)
            {
                int r = rnd.Next(1, 901);
                cr[k] = r;
                cx[k] = rnd.Next(-(Half - r), Half - r + 1);
                cy[k] = rnd.Next(-(Half - r), Half - r + 1);
            }
            progress("Окружности...");
            grid.Reset();
            Series cs = new Series("Брезенхем (окружность)");
            Stopwatch csw = Stopwatch.StartNew();
            for (int k = 0; k < CircleCount; k++)
            {
                RasterEngine.BresenhamCircle(cx[k], cy[k], cr[k], grid);
                if ((k + 1) % 5000 == 0)
                {
                    cs.X.Add(k + 1);
                    cs.Y.Add(csw.Elapsed.TotalMilliseconds);
                }
            }
            csw.Stop();
            result.CirclesByCount.Add(cs);
            double cms = csw.Elapsed.TotalMilliseconds;
            summary.AppendLine();
            summary.AppendLine("ОКРУЖНОСТИ: " + CircleCount + " окружностей, радиус от 1 до 900");
            summary.AppendLine("  Брезенхем: " + cms.ToString("0.0") + " мс, пикселей: " + grid.SetCount + ", " + (cms * 1e6 / grid.SetCount).ToString("0.00") + " нс на пиксель");

            progress("Окружности по радиусу...");
            Series rs = new Series("Брезенхем (окружность)");
            for (int radius = 100; radius <= 900; radius += 100)
            {
                int n = 5000;
                int[] rx = new int[n];
                int[] ry = new int[n];
                for (int k = 0; k < n; k++)
                {
                    rx[k] = rnd.Next(-(Half - radius), Half - radius + 1);
                    ry[k] = rnd.Next(-(Half - radius), Half - radius + 1);
                }
                grid.Reset();
                Stopwatch sw = Stopwatch.StartNew();
                for (int k = 0; k < n; k++)
                {
                    RasterEngine.BresenhamCircle(rx[k], ry[k], radius, grid);
                }
                sw.Stop();
                rs.X.Add(radius);
                rs.Y.Add(sw.Elapsed.TotalMilliseconds);
            }
            result.CirclesByRadius.Add(rs);

            result.Summary = summary.ToString();
            progress("Готово");
            return result;
        }
    }

    public class BenchmarkForm : Form
    {
        Button runButton = new Button();
        Label status = new Label();
        TextBox summary = new TextBox();
        ChartPanel[] charts = new ChartPanel[4];

        public BenchmarkForm()
        {
            Text = "Бенчмарк: 100 000 отрезков и 50 000 окружностей";
            ClientSize = new Size(1100, 800);

            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.ColumnCount = 2;
            table.RowCount = 2;
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            string[] titles =
            {
                "Отрезки: время от количества отрезков",
                "Отрезки: время от длины отрезка (веер из центра)",
                "Окружности: время от количества окружностей",
                "Окружности: время от радиуса (5000 окружностей)"
            };
            string[] xTitles =
            {
                "Количество отрезков",
                "Длина отрезка, пикселей",
                "Количество окружностей",
                "Радиус, пикселей"
            };
            for (int i = 0; i < 4; i++)
            {
                charts[i] = new ChartPanel();
                charts[i].Dock = DockStyle.Fill;
                charts[i].Title = titles[i];
                charts[i].XTitle = xTitles[i];
                charts[i].YTitle = "Время, мс";
                table.Controls.Add(charts[i], i % 2, i / 2);
            }

            Panel top = new Panel();
            top.Dock = DockStyle.Top;
            top.Height = 40;
            runButton.Text = "Запустить замер";
            runButton.Location = new Point(10, 7);
            runButton.Size = new Size(160, 28);
            runButton.Click += RunClick;
            status.Text = "Нажмите кнопку. Замер занимает несколько секунд.";
            status.Location = new Point(185, 13);
            status.AutoSize = true;
            top.Controls.Add(runButton);
            top.Controls.Add(status);

            summary.Dock = DockStyle.Bottom;
            summary.Height = 190;
            summary.Multiline = true;
            summary.ReadOnly = true;
            summary.ScrollBars = ScrollBars.Vertical;
            summary.Font = new Font("Consolas", 9);

            Controls.Add(table);
            Controls.Add(summary);
            Controls.Add(top);
        }

        async void RunClick(object sender, EventArgs e)
        {
            runButton.Enabled = false;
            status.Text = "Идёт замер...";
            BenchmarkResult result = await Task.Run(delegate
            {
                return Benchmark.Run(delegate (string text)
                {
                    if (IsHandleCreated) BeginInvoke(new Action(delegate { status.Text = text; }));
                });
            });
            charts[0].Data = result.LinesByCount;
            charts[1].Data = result.LinesByLength;
            charts[2].Data = result.CirclesByCount;
            charts[3].Data = result.CirclesByRadius;
            summary.Text = result.Summary;
            status.Text = "Готово";
            runButton.Enabled = true;
        }
    }

    public class ChartPanel : Control
    {
        public string Title = "";
        public string XTitle = "";
        public string YTitle = "";

        List<Series> data = new List<Series>();

        static readonly Color[] Colors =
        {
            Color.Crimson, Color.RoyalBlue, Color.ForestGreen, Color.DarkOrange, Color.Purple
        };

        public ChartPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        public List<Series> Data
        {
            get { return data; }
            set
            {
                data = value;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Color.White);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            int left = 60;
            int right = 15;
            int top = 40;
            int bottom = 45;
            int w = Width - left - right;
            int h = Height - top - bottom;
            if (w < 50 || h < 50) return;

            g.DrawString(Title, Font, Brushes.Black, 5, 5);
            g.DrawString(YTitle, Font, Brushes.Gray, 5, 22);
            SizeF xs = g.MeasureString(XTitle, Font);
            g.DrawString(XTitle, Font, Brushes.Gray, left + (w - xs.Width) / 2, Height - 20);

            double maxX = 0;
            double maxY = 0;
            foreach (Series s in data)
            {
                foreach (double v in s.X) maxX = Math.Max(maxX, v);
                foreach (double v in s.Y) maxY = Math.Max(maxY, v);
            }
            if (maxX <= 0) maxX = 1;
            if (maxY <= 0) maxY = 1;
            maxY *= 1.05;

            using (Pen gridPen = new Pen(Color.LightGray))
            {
                for (int i = 0; i <= 5; i++)
                {
                    int gx = left + w * i / 5;
                    int gy = top + h - h * i / 5;
                    g.DrawLine(gridPen, gx, top, gx, top + h);
                    g.DrawLine(gridPen, left, gy, left + w, gy);
                    string tx = (maxX * i / 5).ToString("0");
                    SizeF sx = g.MeasureString(tx, Font);
                    g.DrawString(tx, Font, Brushes.Black, gx - sx.Width / 2, top + h + 3);
                    string ty = (maxY * i / 5).ToString("0.#");
                    SizeF sy = g.MeasureString(ty, Font);
                    g.DrawString(ty, Font, Brushes.Black, left - sy.Width - 3, gy - sy.Height / 2);
                }
            }
            g.DrawRectangle(Pens.Black, left, top, w, h);

            for (int si = 0; si < data.Count; si++)
            {
                Series s = data[si];
                Color color = Colors[si % Colors.Length];
                PointF[] pts = new PointF[s.X.Count];
                for (int i = 0; i < pts.Length; i++)
                {
                    pts[i] = new PointF((float)(left + w * s.X[i] / maxX), (float)(top + h - h * s.Y[i] / maxY));
                }
                using (Pen pen = new Pen(color, 2))
                using (SolidBrush brush = new SolidBrush(color))
                {
                    if (pts.Length >= 2) g.DrawLines(pen, pts);
                    foreach (PointF p in pts) g.FillEllipse(brush, p.X - 3, p.Y - 3, 6, 6);
                    g.FillRectangle(brush, left + 10, top + 8 + si * 16, 10, 10);
                }
                g.DrawString(s.Name, Font, Brushes.Black, left + 24, top + 5 + si * 16);
            }
        }
    }
}
