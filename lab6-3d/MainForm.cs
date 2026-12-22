using System;
using System.Drawing;
using System.Windows.Forms;

namespace Lab6
{
    public class Canvas : Panel
    {
        public Canvas()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
        }
    }

    public class MainForm : Form
    {
        private Scene scene = new Scene();
        private Camera camera = new Camera();

        private Canvas canvas = new Canvas();
        private Panel leftPanel = new Panel();
        private Label infoLabel = new Label();
        private DataGridView matrixGrid = new DataGridView();

        private NumericUpDown seedBox;
        private NumericUpDown[] moveBoxes;
        private NumericUpDown[] scaleBoxes;
        private NumericUpDown[] rotateBoxes;
        private NumericUpDown[] p1Boxes;
        private NumericUpDown[] p2Boxes;
        private NumericUpDown[] lightBoxes;
        private NumericUpDown angleBox;

        private bool dragging = false;
        private Point lastMouse;

        public MainForm()
        {
            Text = "Лабораторная работа №6";
            Width = 1300;
            Height = 800;

            leftPanel.Dock = DockStyle.Left;
            leftPanel.Width = 330;
            leftPanel.AutoScroll = true;

            canvas.Dock = DockStyle.Fill;
            canvas.BackColor = Color.White;
            canvas.Paint += CanvasPaint;
            canvas.MouseDown += CanvasMouseDown;
            canvas.MouseMove += CanvasMouseMove;
            canvas.MouseUp += CanvasMouseUp;
            canvas.MouseWheel += CanvasMouseWheel;
            canvas.MouseEnter += CanvasMouseEnter;
            canvas.Resize += CanvasResize;

            Controls.Add(canvas);
            Controls.Add(leftPanel);

            BuildPanel();
            GenerateClick(null, null);
        }

        private void BuildPanel()
        {
            AddLabel("Seed", 10, 10);
            seedBox = AddBox(10, 30, 4, 0);
            seedBox.Maximum = 100000000;
            AddButton("Сгенерировать", 110, 28, 190, GenerateClick);

            infoLabel.Font = new Font("Consolas", 9);
            infoLabel.Location = new Point(10, 65);
            infoLabel.Size = new Size(300, 165);
            leftPanel.Controls.Add(infoLabel);

            AddLabel("Перенос (dx, dy, dz)", 10, 235);
            moveBoxes = AddThreeBoxes(255, 0, 0, 0, 1);
            AddButton("Перенести", 10, 285, 290, MoveClick);

            AddLabel("Масштаб (sx, sy, sz), можно < 0", 10, 325);
            scaleBoxes = AddThreeBoxes(345, 1, 1, 1, 2);
            AddButton("Масштабировать", 10, 375, 290, ScaleClick);

            AddLabel("Поворот вокруг Ox, Oy, Oz (градусы)", 10, 415);
            rotateBoxes = AddThreeBoxes(435, 0, 0, 0, 1);
            AddButton("Повернуть", 10, 465, 290, RotateClick);

            AddLabel("Ось вращения: точка P1 (x, y, z)", 10, 505);
            p1Boxes = AddThreeBoxes(525, 60, -90, 0, 1);
            AddLabel("Ось вращения: точка P2 (x, y, z)", 10, 555);
            p2Boxes = AddThreeBoxes(575, 60, 90, 40, 1);
            angleBox = AddBox(10, 610, 10, 1);
            AddButton("Повернуть вокруг оси P1P2", 110, 608, 190, AxisClick);

            AddLabel("Источник света (x, y, z)", 10, 650);
            lightBoxes = AddThreeBoxes(670, 200, 250, -300, 1);

            foreach (NumericUpDown box in p1Boxes)
            {
                box.ValueChanged += ParamsChanged;
            }
            foreach (NumericUpDown box in p2Boxes)
            {
                box.ValueChanged += ParamsChanged;
            }
            foreach (NumericUpDown box in lightBoxes)
            {
                box.ValueChanged += ParamsChanged;
            }

            AddLabel("Матрица модели 4x4", 10, 705);
            matrixGrid.Location = new Point(10, 725);
            matrixGrid.Size = new Size(4 * 72 + 2, 4 * 24 + 2);
            matrixGrid.ColumnHeadersVisible = false;
            matrixGrid.RowHeadersVisible = false;
            matrixGrid.AllowUserToAddRows = false;
            matrixGrid.AllowUserToResizeRows = false;
            matrixGrid.AllowUserToResizeColumns = false;
            matrixGrid.ReadOnly = true;
            matrixGrid.ScrollBars = ScrollBars.None;
            for (int i = 0; i < 4; i++)
            {
                matrixGrid.Columns.Add("c" + i, "");
                matrixGrid.Columns[i].Width = 72;
            }
            matrixGrid.Rows.Add(4);
            foreach (DataGridViewRow row in matrixGrid.Rows)
            {
                row.Height = 24;
            }
            leftPanel.Controls.Add(matrixGrid);

            AddButton("Сброс преобразований", 10, 835, 290, ResetClick);
        }

        private void AddLabel(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Location = new Point(x, y);
            leftPanel.Controls.Add(label);
        }

        private NumericUpDown AddBox(int x, int y, decimal value, int decimals)
        {
            NumericUpDown box = new NumericUpDown();
            box.Minimum = -10000;
            box.Maximum = 10000;
            box.DecimalPlaces = decimals;
            box.Value = value;
            box.Width = 90;
            box.Location = new Point(x, y);
            leftPanel.Controls.Add(box);
            return box;
        }

        private NumericUpDown[] AddThreeBoxes(int y, decimal a, decimal b, decimal c, int decimals)
        {
            NumericUpDown[] boxes = new NumericUpDown[3];
            boxes[0] = AddBox(10, y, a, decimals);
            boxes[1] = AddBox(108, y, b, decimals);
            boxes[2] = AddBox(206, y, c, decimals);
            return boxes;
        }

        private void AddButton(string text, int x, int y, int width, EventHandler handler)
        {
            Button button = new Button();
            button.Text = text;
            button.Location = new Point(x, y);
            button.Size = new Size(width, 28);
            button.Click += handler;
            leftPanel.Controls.Add(button);
        }

        private double Value(NumericUpDown box)
        {
            return (double)box.Value;
        }

        private double[] ReadPoint(NumericUpDown[] boxes)
        {
            return new double[] { Value(boxes[0]), Value(boxes[1]), Value(boxes[2]) };
        }

        private void GenerateClick(object sender, EventArgs e)
        {
            scene.Generate((int)seedBox.Value);
            camera.Target = new double[] { 0, 0, scene.Part.H / 2 };
            ReadParams();
            UpdateAll();
        }

        private void MoveClick(object sender, EventArgs e)
        {
            scene.Apply(Matrix4.Translation(Value(moveBoxes[0]), Value(moveBoxes[1]), Value(moveBoxes[2])));
            UpdateAll();
        }

        private void ScaleClick(object sender, EventArgs e)
        {
            scene.Apply(Matrix4.Scale(Value(scaleBoxes[0]), Value(scaleBoxes[1]), Value(scaleBoxes[2])));
            UpdateAll();
        }

        private void RotateClick(object sender, EventArgs e)
        {
            scene.Apply(Matrix4.RotX(Value(rotateBoxes[0])));
            scene.Apply(Matrix4.RotY(Value(rotateBoxes[1])));
            scene.Apply(Matrix4.RotZ(Value(rotateBoxes[2])));
            UpdateAll();
        }

        private void AxisClick(object sender, EventArgs e)
        {
            ReadParams();
            scene.Apply(Matrix4.RotAxis(scene.P1, scene.P2, Value(angleBox)));
            UpdateAll();
        }

        private void ResetClick(object sender, EventArgs e)
        {
            scene.Reset();
            UpdateAll();
        }

        private void ParamsChanged(object sender, EventArgs e)
        {
            ReadParams();
            canvas.Invalidate();
        }

        private void ReadParams()
        {
            scene.P1 = ReadPoint(p1Boxes);
            scene.P2 = ReadPoint(p2Boxes);
            scene.Light = ReadPoint(lightBoxes);
        }

        private void UpdateAll()
        {
            Part p = scene.Part;
            double[] c = scene.Centroid();
            string check = p.Euler == 0 ? "OK" : "ОШИБКА";

            infoLabel.Text =
                "N = " + p.N + ", M = " + p.M + "\n" +
                "Rout = " + p.Rout.ToString("F1") + ", Rin = " + p.Rin.ToString("F1") + "\n" +
                "rhole = " + p.RHole.ToString("F1") + ", H = " + p.H.ToString("F0") + "\n" +
                "Смещение: " + p.Dx.ToString("F1") + "; " + p.Dy.ToString("F1") + "\n" +
                "Закрутка " + p.Twist.ToString("F1") + ", конус " + p.Taper.ToString("F2") + "\n" +
                "V = " + p.V + ", E = " + p.E + ", F = " + p.F + "\n" +
                "V - E + F = " + p.Euler + " (" + check + ")\n" +
                "Центр масс:\n" +
                "  " + c[0].ToString("F2") + "; " + c[1].ToString("F2") + "; " + c[2].ToString("F2") + "\n" +
                "Площадь: " + scene.SurfaceArea().ToString("F1");

            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < 4; j++)
                {
                    matrixGrid.Rows[i].Cells[j].Value = scene.Model.m[i, j].ToString("F3");
                }
            }
            matrixGrid.ClearSelection();
            canvas.Invalidate();
        }

        private Rectangle[] GetAreas()
        {
            int w = canvas.ClientSize.Width;
            int h = canvas.ClientSize.Height;
            int mainWidth = w * 6 / 10;
            int sideWidth = w - mainWidth;
            int sideHeight = h / 3;
            return new Rectangle[]
            {
                new Rectangle(0, 0, mainWidth, h),
                new Rectangle(mainWidth, 0, sideWidth, sideHeight),
                new Rectangle(mainWidth, sideHeight, sideWidth, sideHeight),
                new Rectangle(mainWidth, sideHeight * 2, sideWidth, h - sideHeight * 2)
            };
        }

        private void CanvasPaint(object sender, PaintEventArgs e)
        {
            Rectangle[] areas = GetAreas();
            Renderer.DrawPerspective(e.Graphics, areas[0], scene, camera);
            Renderer.DrawOrtho(e.Graphics, areas[1], scene, 0);
            Renderer.DrawOrtho(e.Graphics, areas[2], scene, 1);
            Renderer.DrawOrtho(e.Graphics, areas[3], scene, 2);
        }

        private void CanvasResize(object sender, EventArgs e)
        {
            canvas.Invalidate();
        }

        private void CanvasMouseEnter(object sender, EventArgs e)
        {
            canvas.Focus();
        }

        private void CanvasMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && GetAreas()[0].Contains(e.Location))
            {
                dragging = true;
                lastMouse = e.Location;
            }
        }

        private void CanvasMouseMove(object sender, MouseEventArgs e)
        {
            if (dragging)
            {
                camera.Orbit(e.X - lastMouse.X, e.Y - lastMouse.Y);
                lastMouse = e.Location;
                canvas.Invalidate();
            }
        }

        private void CanvasMouseUp(object sender, MouseEventArgs e)
        {
            dragging = false;
        }

        private void CanvasMouseWheel(object sender, MouseEventArgs e)
        {
            if (GetAreas()[0].Contains(e.Location))
            {
                camera.Zoom(e.Delta);
                canvas.Invalidate();
            }
        }
    }
}
