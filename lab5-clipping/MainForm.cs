using System.Globalization;

class Canvas : Panel
{
    public Canvas()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }
}

class MainForm : Form
{
    List<Seg> segs = new();
    List<Seg> visible = new();
    double xmin, ymin, xmax, ymax;
    List<Pt> poly = new();

    double scale = 30, offX = 50, offY = 400;
    Point last;

    Canvas canvas = new Canvas();
    ComboBox mode = new ComboBox();
    Label info = new Label();

    public MainForm()
    {
        Text = "Отсечение отрезков (вариант 4)";
        Size = new Size(1000, 700);

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40 };
        var btnFile = new Button { Text = "Открыть отрезки", AutoSize = true };
        var btnPoly = new Button { Text = "Открыть многоугольник", AutoSize = true };
        var btnFit = new Button { Text = "Вписать", AutoSize = true };
        mode.DropDownStyle = ComboBoxStyle.DropDownList;
        mode.Items.Add("Окно: прямоугольник (Коэн-Сазерленд)");
        mode.Items.Add("Окно: выпуклый многоугольник (Цирус-Бек)");
        mode.SelectedIndex = 0;
        mode.Width = 280;
        info.AutoSize = true;
        info.Padding = new Padding(10, 6, 0, 0);
        top.Controls.AddRange(new Control[] { btnFile, btnPoly, btnFit, mode, info });

        canvas.Dock = DockStyle.Fill;
        canvas.BackColor = Color.White;
        Controls.Add(canvas);
        Controls.Add(top);

        btnFile.Click += (s, e) => OpenSegments();
        btnPoly.Click += (s, e) => OpenPolygon();
        btnFit.Click += (s, e) => { Fit(); canvas.Invalidate(); };
        mode.SelectedIndexChanged += (s, e) => { Recalc(); canvas.Invalidate(); };
        canvas.Paint += Draw;
        canvas.MouseDown += (s, e) => last = e.Location;
        canvas.MouseMove += OnMove;
        canvas.MouseWheel += OnWheel;
        canvas.MouseEnter += (s, e) => canvas.Focus();

        LoadDefault();
        Shown += (s, e) => { Fit(); canvas.Invalidate(); };
    }

    void LoadDefault()
    {
        segs = new List<Seg>
        {
            new Seg(-2, 4, 12, 4),
            new Seg(3, -3, 3, 11),
            new Seg(0, 0, 10, 0),
            new Seg(10, 8, 10, 8),
            new Seg(-5, -4, 15, 12),
            new Seg(2, 2, 6, 5),
            new Seg(-5, 10, -1, 12),
            new Seg(-3, 1, 5, 9),
        };
        xmin = 0; ymin = 0; xmax = 10; ymax = 8;
        poly = new List<Pt>
        {
            new Pt(3, 0), new Pt(10, 3), new Pt(10, 6),
            new Pt(5, 8), new Pt(0, 6), new Pt(0, 2),
        };
        Recalc();
    }

    static double[] ReadNumbers(string path)
    {
        var parts = File.ReadAllText(path).Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        return parts.Select(p => double.Parse(p.Replace(',', '.'), CultureInfo.InvariantCulture)).ToArray();
    }

    void OpenSegments()
    {
        var dlg = new OpenFileDialog();
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            double[] t = ReadNumbers(dlg.FileName);
            int n = (int)t[0];
            var list = new List<Seg>();
            for (int i = 0; i < n; i++)
                list.Add(new Seg(t[1 + i * 4], t[2 + i * 4], t[3 + i * 4], t[4 + i * 4]));
            segs = list;
            int k = 1 + n * 4;
            xmin = t[k]; ymin = t[k + 1]; xmax = t[k + 2]; ymax = t[k + 3];
            Recalc();
            Fit();
            canvas.Invalidate();
        }
        catch
        {
            MessageBox.Show("Неверный формат файла");
        }
    }

    void OpenPolygon()
    {
        var dlg = new OpenFileDialog();
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            double[] t = ReadNumbers(dlg.FileName);
            int k = (int)t[0];
            var list = new List<Pt>();
            for (int i = 0; i < k; i++)
                list.Add(new Pt(t[1 + i * 2], t[2 + i * 2]));
            double area = 0;
            for (int i = 0; i < k; i++)
            {
                Pt a = list[i];
                Pt b = list[(i + 1) % k];
                area += a.X * b.Y - b.X * a.Y;
            }
            if (area < 0) list.Reverse();
            poly = list;
            mode.SelectedIndex = 1;
            Recalc();
            Fit();
            canvas.Invalidate();
        }
        catch
        {
            MessageBox.Show("Неверный формат файла");
        }
    }

    List<Pt> RectPolygon()
    {
        return new List<Pt> { new Pt(xmin, ymin), new Pt(xmax, ymin), new Pt(xmax, ymax), new Pt(xmin, ymax) };
    }

    List<Pt> Window()
    {
        return mode.SelectedIndex == 0 ? RectPolygon() : poly;
    }

    void Recalc()
    {
        visible.Clear();
        long opsCohen = 0, opsBeck = 0;

        if (mode.SelectedIndex == 0)
        {
            Clipper.Ops = 0;
            foreach (var s in segs)
                if (Clipper.CohenSutherland(s, xmin, ymin, xmax, ymax, out Seg r))
                    visible.Add(r);
            opsCohen = Clipper.Ops;

            Clipper.Ops = 0;
            var rect = RectPolygon();
            foreach (var s in segs)
                Clipper.CyrusBeck(s, rect, out Seg r);
            opsBeck = Clipper.Ops;

            info.Text = $"Коэн-Сазерленд: {opsCohen} операций | Цирус-Бек: {opsBeck} операций | видимых: {visible.Count} из {segs.Count}";
        }
        else
        {
            Clipper.Ops = 0;
            foreach (var s in segs)
                if (Clipper.CyrusBeck(s, poly, out Seg r))
                    visible.Add(r);
            opsBeck = Clipper.Ops;

            info.Text = $"Цирус-Бек: {opsBeck} операций | видимых: {visible.Count} из {segs.Count}";
        }
    }

    void Fit()
    {
        var xs = new List<double> { xmin, xmax };
        var ys = new List<double> { ymin, ymax };
        foreach (var s in segs)
        {
            xs.Add(s.X1); xs.Add(s.X2);
            ys.Add(s.Y1); ys.Add(s.Y2);
        }
        foreach (var p in poly)
        {
            xs.Add(p.X);
            ys.Add(p.Y);
        }
        double minX = xs.Min(), maxX = xs.Max(), minY = ys.Min(), maxY = ys.Max();
        double w = Math.Max(maxX - minX, 1e-6);
        double h = Math.Max(maxY - minY, 1e-6);
        scale = Math.Min(canvas.Width / w, canvas.Height / h) * 0.8;
        offX = canvas.Width / 2.0 - (minX + maxX) / 2 * scale;
        offY = canvas.Height / 2.0 + (minY + maxY) / 2 * scale;
    }

    float SX(double x) => (float)(x * scale + offX);
    float SY(double y) => (float)(offY - y * scale);

    void Draw(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        DrawGrid(g);

        var pen = new Pen(Color.Gray, 1);
        foreach (var s in segs)
            g.DrawLine(pen, SX(s.X1), SY(s.Y1), SX(s.X2), SY(s.Y2));

        var win = Window();
        var pts = win.Select(p => new PointF(SX(p.X), SY(p.Y))).ToArray();
        if (pts.Length > 1)
            g.DrawPolygon(new Pen(Color.Blue, 2), pts);

        var red = new Pen(Color.Red, 3);
        foreach (var s in visible)
        {
            g.DrawLine(red, SX(s.X1), SY(s.Y1), SX(s.X2), SY(s.Y2));
            if (Math.Abs(s.X1 - s.X2) < Clipper.Eps && Math.Abs(s.Y1 - s.Y2) < Clipper.Eps)
                g.FillEllipse(Brushes.Red, SX(s.X1) - 4, SY(s.Y1) - 4, 8, 8);
        }
    }

    void DrawGrid(Graphics g)
    {
        double raw = 60 / scale;
        double mag = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double ratio = raw / mag;
        double step = ratio < 2 ? 2 * mag : ratio < 5 ? 5 * mag : 10 * mag;

        double left = (0 - offX) / scale;
        double right = (canvas.Width - offX) / scale;
        double bottom = (offY - canvas.Height) / scale;
        double top = offY / scale;

        var gridPen = new Pen(Color.LightGray, 1);
        var font = new Font("Arial", 8);

        for (double x = Math.Floor(left / step) * step; x <= right; x += step)
        {
            g.DrawLine(gridPen, SX(x), 0, SX(x), canvas.Height);
            g.DrawString(Math.Round(x, 6).ToString(CultureInfo.InvariantCulture), font, Brushes.Black, SX(x) + 2, canvas.Height - 15);
        }
        for (double y = Math.Floor(bottom / step) * step; y <= top; y += step)
        {
            g.DrawLine(gridPen, 0, SY(y), canvas.Width, SY(y));
            g.DrawString(Math.Round(y, 6).ToString(CultureInfo.InvariantCulture), font, Brushes.Black, 2, SY(y) - 12);
        }

        var axisPen = new Pen(Color.Black, 2);
        g.DrawLine(axisPen, SX(0), 0, SX(0), canvas.Height);
        g.DrawLine(axisPen, 0, SY(0), canvas.Width, SY(0));
    }

    void OnMove(object sender, MouseEventArgs e)
    {
        int dx = e.X - last.X;
        int dy = e.Y - last.Y;
        last = e.Location;

        if (e.Button == MouseButtons.Left)
        {
            offX += dx;
            offY += dy;
            canvas.Invalidate();
        }
        else if (e.Button == MouseButtons.Right)
        {
            double mx = dx / scale;
            double my = -dy / scale;
            xmin += mx; xmax += mx;
            ymin += my; ymax += my;
            for (int i = 0; i < poly.Count; i++)
                poly[i] = new Pt(poly[i].X + mx, poly[i].Y + my);
            Recalc();
            canvas.Invalidate();
        }
    }

    void OnWheel(object sender, MouseEventArgs e)
    {
        double wx = (e.X - offX) / scale;
        double wy = (offY - e.Y) / scale;
        scale *= e.Delta > 0 ? 1.1 : 1 / 1.1;
        offX = e.X - wx * scale;
        offY = e.Y + wy * scale;
        canvas.Invalidate();
    }
}
