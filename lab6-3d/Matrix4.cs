using System;

namespace Lab6
{
    public class Matrix4
    {
        public double[,] m = new double[4, 4];

        public static Matrix4 Identity()
        {
            Matrix4 r = new Matrix4();
            for (int i = 0; i < 4; i++)
            {
                r.m[i, i] = 1;
            }
            return r;
        }

        public static Matrix4 Mul(Matrix4 a, Matrix4 b)
        {
            Matrix4 r = new Matrix4();
            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < 4; j++)
                {
                    for (int k = 0; k < 4; k++)
                    {
                        r.m[i, j] += a.m[i, k] * b.m[k, j];
                    }
                }
            }
            return r;
        }

        public double[] Apply(double[] v)
        {
            double[] r = new double[4];
            for (int i = 0; i < 4; i++)
            {
                r[i] = m[i, 0] * v[0] + m[i, 1] * v[1] + m[i, 2] * v[2] + m[i, 3] * v[3];
            }
            return r;
        }

        public double Det3()
        {
            return m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1])
                 - m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0])
                 + m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]);
        }

        public static Matrix4 Translation(double dx, double dy, double dz)
        {
            Matrix4 r = Identity();
            r.m[0, 3] = dx;
            r.m[1, 3] = dy;
            r.m[2, 3] = dz;
            return r;
        }

        public static Matrix4 Scale(double sx, double sy, double sz)
        {
            Matrix4 r = Identity();
            r.m[0, 0] = sx;
            r.m[1, 1] = sy;
            r.m[2, 2] = sz;
            return r;
        }

        public static Matrix4 RotX(double deg)
        {
            double a = deg * Math.PI / 180;
            Matrix4 r = Identity();
            r.m[1, 1] = Math.Cos(a);
            r.m[1, 2] = -Math.Sin(a);
            r.m[2, 1] = Math.Sin(a);
            r.m[2, 2] = Math.Cos(a);
            return r;
        }

        public static Matrix4 RotY(double deg)
        {
            double a = deg * Math.PI / 180;
            Matrix4 r = Identity();
            r.m[0, 0] = Math.Cos(a);
            r.m[0, 2] = Math.Sin(a);
            r.m[2, 0] = -Math.Sin(a);
            r.m[2, 2] = Math.Cos(a);
            return r;
        }

        public static Matrix4 RotZ(double deg)
        {
            double a = deg * Math.PI / 180;
            Matrix4 r = Identity();
            r.m[0, 0] = Math.Cos(a);
            r.m[0, 1] = -Math.Sin(a);
            r.m[1, 0] = Math.Sin(a);
            r.m[1, 1] = Math.Cos(a);
            return r;
        }

        public static Matrix4 RotAxis(double[] p1, double[] p2, double deg)
        {
            double[] u = Vec.Normalize(Vec.Sub(p2, p1));
            double a = deg * Math.PI / 180;
            double c = Math.Cos(a);
            double s = Math.Sin(a);
            double t = 1 - c;

            Matrix4 rot = Identity();
            rot.m[0, 0] = c + u[0] * u[0] * t;
            rot.m[0, 1] = u[0] * u[1] * t - u[2] * s;
            rot.m[0, 2] = u[0] * u[2] * t + u[1] * s;
            rot.m[1, 0] = u[1] * u[0] * t + u[2] * s;
            rot.m[1, 1] = c + u[1] * u[1] * t;
            rot.m[1, 2] = u[1] * u[2] * t - u[0] * s;
            rot.m[2, 0] = u[2] * u[0] * t - u[1] * s;
            rot.m[2, 1] = u[2] * u[1] * t + u[0] * s;
            rot.m[2, 2] = c + u[2] * u[2] * t;

            Matrix4 toOrigin = Translation(-p1[0], -p1[1], -p1[2]);
            Matrix4 back = Translation(p1[0], p1[1], p1[2]);
            return Mul(back, Mul(rot, toOrigin));
        }

        public static Matrix4 LookAt(double[] eye, double[] target, double[] up)
        {
            double[] forward = Vec.Normalize(Vec.Sub(target, eye));
            double[] right = Vec.Normalize(Vec.Cross(forward, up));
            double[] realUp = Vec.Cross(right, forward);

            Matrix4 r = Identity();
            for (int i = 0; i < 3; i++)
            {
                r.m[0, i] = right[i];
                r.m[1, i] = realUp[i];
                r.m[2, i] = -forward[i];
            }
            r.m[0, 3] = -Vec.Dot(right, eye);
            r.m[1, 3] = -Vec.Dot(realUp, eye);
            r.m[2, 3] = Vec.Dot(forward, eye);
            return r;
        }

        public static Matrix4 Perspective(double fovDeg, double aspect, double near, double far)
        {
            double f = 1 / Math.Tan(fovDeg * Math.PI / 360);
            Matrix4 r = new Matrix4();
            r.m[0, 0] = f / aspect;
            r.m[1, 1] = f;
            r.m[2, 2] = (far + near) / (near - far);
            r.m[2, 3] = 2 * far * near / (near - far);
            r.m[3, 2] = -1;
            return r;
        }
    }

    public static class Vec
    {
        public static double[] Sub(double[] a, double[] b)
        {
            return new double[] { a[0] - b[0], a[1] - b[1], a[2] - b[2] };
        }

        public static double Dot(double[] a, double[] b)
        {
            return a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
        }

        public static double[] Cross(double[] a, double[] b)
        {
            return new double[]
            {
                a[1] * b[2] - a[2] * b[1],
                a[2] * b[0] - a[0] * b[2],
                a[0] * b[1] - a[1] * b[0]
            };
        }

        public static double Length(double[] a)
        {
            return Math.Sqrt(Dot(a, a));
        }

        public static double[] Normalize(double[] a)
        {
            double len = Length(a);
            if (len < 1e-12)
            {
                return a;
            }
            return new double[] { a[0] / len, a[1] / len, a[2] / len };
        }
    }
}
