using System;
using System.Drawing;
using System.Windows.Forms;

namespace Lab4Raster
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public class MainForm : Form
    {
        VirtualGrid grid = new VirtualGrid(401, 401);
        GridPainter painter = new GridPainter();
        ComboBox algoBox = new ComboBox();
        NumericUpDown numX1;
        NumericUpDown numY1;
        NumericUpDown numX2;
        NumericUpDown numY2;
        NumericUpDown numR;
        NumericUpDown numScale;
        Label hoverLabel = new Label();

        public MainForm()
        {
            Text = "Лабораторная 4. Базовые растровые алгоритмы";
            ClientSize = new Size(1100, 700);
            MinimumSize = new Size(800, 560);

            painter.Grid = grid;
            painter.Dock = DockStyle.Fill;

            Panel left = new Panel();
            left.Dock = DockStyle.Left;
            left.Width = 300;
            Controls.Add(painter);
            Controls.Add(left);

            MakeLabel(left, "Алгоритм:", 10, 10);
            algoBox.DropDownStyle = ComboBoxStyle.DropDownList;
            algoBox.Items.AddRange(new object[]
            {
                "Пошаговый алгоритм",
                "ЦДА",
                "Брезенхем (отрезок)",
                "Брезенхем (окружность)",
                "Ву (сглаживание)",
                "Кастл-Питвей (отрезок)"
            });
            algoBox.SelectedIndex = 2;
            algoBox.Location = new Point(10, 30);
            algoBox.Width = 275;
            left.Controls.Add(algoBox);

            MakeLabel(left, "Точка 1 (для окружности - центр):", 10, 65);
            MakeLabel(left, "X1", 10, 92);
            numX1 = MakeNum(left, 35, 89, 0, -200, 200);
            MakeLabel(left, "Y1", 120, 92);
            numY1 = MakeNum(left, 145, 89, 0, -200, 200);
            MakeLabel(left, "Точка 2:", 10, 122);
            MakeLabel(left, "X2", 10, 149);
            numX2 = MakeNum(left, 35, 146, 10, -200, 200);
            MakeLabel(left, "Y2", 120, 149);
            numY2 = MakeNum(left, 145, 146, 5, -200, 200);
            MakeLabel(left, "Радиус R (окружность):", 10, 180);
            numR = MakeNum(left, 170, 177, 8, 0, 200);

            Button buildButton = MakeButton(left, "Построить", 10, 210, 130);
            Button clearButton = MakeButton(left, "Очистить", 150, 210, 135);

            MakeLabel(left, "Масштаб (пикселей на клетку):", 10, 250);
            numScale = MakeNum(left, 200, 247, 24, 4, 80);

            Button benchButton = MakeButton(left, "Бенчмарк (стресс-тест)", 10, 280, 275);

            hoverLabel.Text = "x = -, y = -";
            hoverLabel.Location = new Point(10, 320);
            hoverLabel.AutoSize = true;
            left.Controls.Add(hoverLabel);

            buildButton.Click += BuildClick;
            clearButton.Click += delegate
            {
                grid.Reset();
                painter.Invalidate();
            };
            benchButton.Click += delegate { new BenchmarkForm().Show(); };
            numScale.ValueChanged += delegate { painter.CellSize = (int)numScale.Value; };
            painter.MouseWheel += delegate (object s, MouseEventArgs e)
            {
                int v = (int)numScale.Value + (e.Delta > 0 ? 2 : -2);
                v = Math.Max(4, Math.Min(80, v));
                numScale.Value = v;
            };
            painter.CellHover += delegate (int x, int y)
            {
                hoverLabel.Text = "x = " + x + ", y = " + y;
            };

            painter.CellSize = 24;
            BuildClick(null, null);
        }

        void BuildClick(object sender, EventArgs e)
        {
            grid.Reset();
            int x1 = (int)numX1.Value;
            int y1 = (int)numY1.Value;
            int x2 = (int)numX2.Value;
            int y2 = (int)numY2.Value;
            int r = (int)numR.Value;

            switch (algoBox.SelectedIndex)
            {
                case 0:
                    RasterEngine.StepLine(x1, y1, x2, y2, grid);
                    break;
                case 1:
                    RasterEngine.DDALine(x1, y1, x2, y2, grid);
                    break;
                case 2:
                    RasterEngine.BresenhamLine(x1, y1, x2, y2, grid);
                    break;
                case 3:
                    RasterEngine.BresenhamCircle(x1, y1, r, grid);
                    break;
                case 4:
                    RasterEngine.WuLine(x1, y1, x2, y2, grid);
                    break;
                case 5:
                    RasterEngine.CastlePitteway(x1, y1, x2, y2, grid);
                    break;
            }
            painter.Invalidate();
        }

        Label MakeLabel(Panel p, string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.AutoSize = true;
            p.Controls.Add(l);
            return l;
        }

        NumericUpDown MakeNum(Panel p, int x, int y, int value, int min, int max)
        {
            NumericUpDown n = new NumericUpDown();
            n.Minimum = min;
            n.Maximum = max;
            n.Value = value;
            n.Location = new Point(x, y);
            n.Width = 65;
            p.Controls.Add(n);
            return n;
        }

        Button MakeButton(Panel p, string text, int x, int y, int width)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(width, 28);
            p.Controls.Add(b);
            return b;
        }
    }

    public class GridPainter : Control
    {
        public VirtualGrid Grid;
        public event Action<int, int> CellHover;

        int cellSize = 24;
        int panX;
        int panY;
        int lastX;
        int lastY;
        bool dragging;

        public GridPainter()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        public int CellSize
        {
            get { return cellSize; }
            set
            {
                cellSize = value;
                Invalidate();
            }
        }

        // Целые координаты - это линии сетки. Клетка (x; y) лежит между линиями x и x+1, y и y+1.
        // ScreenX(x) - экранная координата вертикальной линии x (левая граница клетки x).
        // ScreenY(y) - экранная координата горизонтальной линии y (нижняя граница клетки y); на экране Y растёт вниз.
        int ScreenX(int x)
        {
            return Width / 2 + panX + x * cellSize;
        }

        int ScreenY(int y)
        {
            return Height / 2 + panY - y * cellSize;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Color.White);
            if (Grid == null) return;

            int xMin = (int)Math.Floor((-Width / 2.0 - panX) / cellSize) - 1;
            int xMax = (int)Math.Ceiling((Width / 2.0 - panX) / cellSize) + 1;
            int yMin = (int)Math.Floor((panY - Height / 2.0) / cellSize) - 1;
            int yMax = (int)Math.Ceiling((Height / 2.0 + panY) / cellSize) + 1;
            xMin = Math.Max(xMin, Grid.MinX);
            xMax = Math.Min(xMax, Grid.MaxX);
            yMin = Math.Max(yMin, Grid.MinY);
            yMax = Math.Min(yMax, Grid.MaxY);

            SolidBrush pixelBrush = new SolidBrush(Color.Black);
            for (int y = yMin; y <= yMax; y++)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    double v = Grid.Get(x, y);
                    if (v <= 0) continue;
                    if (v > 1) v = 1;
                    int r = 255 - (int)((255 - 20) * v);
                    int gr = 255 - (int)((255 - 60) * v);
                    int b = 255 - (int)((255 - 170) * v);
                    pixelBrush.Color = Color.FromArgb(r, gr, b);
                    g.FillRectangle(pixelBrush, ScreenX(x), ScreenY(y + 1), cellSize, cellSize);
                }
            }
            pixelBrush.Dispose();

            if (cellSize >= 6)
            {
                SolidBrush gridBrush = new SolidBrush(Color.FromArgb(200, 200, 200));
                for (int x = xMin; x <= xMax + 1; x++)
                {
                    g.FillRectangle(gridBrush, ScreenX(x), 0, 1, Height);
                }
                for (int y = yMin; y <= yMax + 1; y++)
                {
                    g.FillRectangle(gridBrush, 0, ScreenY(y), Width, 1);
                }
                gridBrush.Dispose();
            }

            // красные оси идут по границам клеток (по линиям сетки x = 0 и y = 0)
            int sx0 = ScreenX(0);
            int sy0 = ScreenY(0);
            SolidBrush axisBrush = new SolidBrush(Color.Crimson);
            g.FillRectangle(axisBrush, 0, sy0 - 1, Width, 2);
            g.FillRectangle(axisBrush, sx0 - 1, 0, 2, Height);
            axisBrush.Dispose();

            int step = 1;
            int[] steps = { 1, 2, 5, 10, 20, 50 };
            foreach (int s in steps)
            {
                step = s;
                if (s * cellSize >= 30) break;
            }

            int labelY = Math.Min(Math.Max(sy0 + 3, 0), Height - 16);
            int labelX = Math.Min(Math.Max(sx0 + 4, 0), Width - 34);
            for (int x = xMin; x <= xMax + 1; x++)
            {
                if (x % step != 0) continue;
                g.DrawString(x.ToString(), Font, Brushes.Black, ScreenX(x) - 8, labelY);
            }
            for (int y = yMin; y <= yMax + 1; y++)
            {
                if (y % step != 0 || y == 0) continue;
                g.DrawString(y.ToString(), Font, Brushes.Black, labelX, ScreenY(y) - 7);
            }
            g.DrawString("X", Font, Brushes.Crimson, Width - 16, Math.Min(Math.Max(sy0 - 18, 0), Height - 16));
            g.DrawString("Y", Font, Brushes.Crimson, Math.Min(Math.Max(sx0 + 6, 0), Width - 16), 2);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            Focus();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            dragging = true;
            lastX = e.X;
            lastY = e.Y;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging)
            {
                panX += e.X - lastX;
                panY += e.Y - lastY;
                lastX = e.X;
                lastY = e.Y;
                Invalidate();
            }
            if (CellHover != null)
            {
                int x = (int)Math.Floor((e.X - Width / 2 - panX) / (double)cellSize);
                int y = (int)Math.Floor((Height / 2 + panY - e.Y) / (double)cellSize);
                CellHover(x, y);
            }
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            panX = 0;
            panY = 0;
            Invalidate();
        }
    }
}
