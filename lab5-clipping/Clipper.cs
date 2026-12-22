record struct Pt(double X, double Y);

record struct Seg(double X1, double Y1, double X2, double Y2);

static class Clipper
{
    public const double Eps = 1e-7;
    public static long Ops;

    static int Code(double x, double y, double xmin, double ymin, double xmax, double ymax)
    {
        int c = 0;
        if (x < xmin - Eps) c |= 1;
        else if (x > xmax + Eps) c |= 2;
        if (y < ymin - Eps) c |= 4;
        else if (y > ymax + Eps) c |= 8;
        return c;
    }

    public static bool CohenSutherland(Seg s, double xmin, double ymin, double xmax, double ymax, out Seg result)
    {
        double x1 = s.X1, y1 = s.Y1, x2 = s.X2, y2 = s.Y2;
        int c1 = Code(x1, y1, xmin, ymin, xmax, ymax);
        int c2 = Code(x2, y2, xmin, ymin, xmax, ymax);

        while (true)
        {
            if ((c1 | c2) == 0)
            {
                result = new Seg(x1, y1, x2, y2);
                return true;
            }
            if ((c1 & c2) != 0)
            {
                result = default;
                return false;
            }

            int c = c1 != 0 ? c1 : c2;
            double x, y;
            if ((c & 8) != 0)
            {
                x = x1 + (x2 - x1) * (ymax - y1) / (y2 - y1);
                y = ymax;
            }
            else if ((c & 4) != 0)
            {
                x = x1 + (x2 - x1) * (ymin - y1) / (y2 - y1);
                y = ymin;
            }
            else if ((c & 2) != 0)
            {
                y = y1 + (y2 - y1) * (xmax - x1) / (x2 - x1);
                x = xmax;
            }
            else
            {
                y = y1 + (y2 - y1) * (xmin - x1) / (x2 - x1);
                x = xmin;
            }
            Ops += 2;

            if (c == c1)
            {
                x1 = x;
                y1 = y;
                c1 = Code(x1, y1, xmin, ymin, xmax, ymax);
            }
            else
            {
                x2 = x;
                y2 = y;
                c2 = Code(x2, y2, xmin, ymin, xmax, ymax);
            }
        }
    }

    public static bool CyrusBeck(Seg s, List<Pt> poly, out Seg result)
    {
        double dx = s.X2 - s.X1;
        double dy = s.Y2 - s.Y1;
        double tIn = 0, tOut = 1;

        for (int i = 0; i < poly.Count; i++)
        {
            Pt a = poly[i];
            Pt b = poly[(i + 1) % poly.Count];
            double nx = -(b.Y - a.Y);
            double ny = b.X - a.X;
            double num = nx * (s.X1 - a.X) + ny * (s.Y1 - a.Y);
            double den = nx * dx + ny * dy;
            Ops += 4;

            if (Math.Abs(den) < Eps)
            {
                if (num < -Eps)
                {
                    result = default;
                    return false;
                }
                continue;
            }

            double t = -num / den;
            Ops += 1;
            if (den > 0)
            {
                if (t > tIn) tIn = t;
            }
            else
            {
                if (t < tOut) tOut = t;
            }
        }

        if (tIn > tOut + Eps)
        {
            result = default;
            return false;
        }

        result = new Seg(s.X1 + dx * tIn, s.Y1 + dy * tIn, s.X1 + dx * tOut, s.Y1 + dy * tOut);
        return true;
    }
}
