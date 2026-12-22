using System;
using System.Collections.Generic;

namespace Lab6
{
    public class Scene
    {
        public Part Part = new Part();
        public Matrix4 Model = Matrix4.Identity();
        public double[] P1 = new double[] { 60, -90, 0 };
        public double[] P2 = new double[] { 60, 90, 40 };
        public double[] Light = new double[] { 200, 250, -300 };

        public void Generate(int seed)
        {
            Part.Build(seed);
            Model = Matrix4.Identity();
        }

        public void Apply(Matrix4 t)
        {
            Model = Matrix4.Mul(t, Model);
        }

        public void Reset()
        {
            Model = Matrix4.Identity();
        }

        public bool IsMirrored()
        {
            return Model.Det3() < 0;
        }

        public List<double[]> WorldVertices()
        {
            List<double[]> result = new List<double[]>();
            foreach (double[] v in Part.Vertices)
            {
                result.Add(Model.Apply(v));
            }
            return result;
        }

        public double[] Centroid()
        {
            double[] sum = new double[3];
            List<double[]> world = WorldVertices();
            foreach (double[] v in world)
            {
                sum[0] += v[0];
                sum[1] += v[1];
                sum[2] += v[2];
            }
            for (int i = 0; i < 3; i++)
            {
                sum[i] /= world.Count;
            }
            return sum;
        }

        public double SurfaceArea()
        {
            List<double[]> world = WorldVertices();
            double area = 0;
            foreach (int[] t in Part.Triangles)
            {
                double[] ab = Vec.Sub(world[t[1]], world[t[0]]);
                double[] ac = Vec.Sub(world[t[2]], world[t[0]]);
                area += Vec.Length(Vec.Cross(ab, ac)) / 2;
            }
            return area;
        }
    }

    public class Camera
    {
        public double Yaw = 0.6;
        public double Pitch = 0.4;
        public double Distance = 450;
        public double Fov = 50;
        public double[] Target = new double[] { 0, 0, 30 };

        public double[] Eye()
        {
            return new double[]
            {
                Target[0] + Distance * Math.Cos(Pitch) * Math.Sin(Yaw),
                Target[1] + Distance * Math.Sin(Pitch),
                Target[2] + Distance * Math.Cos(Pitch) * Math.Cos(Yaw)
            };
        }

        public void Orbit(double dx, double dy)
        {
            Yaw -= dx * 0.01;
            Pitch += dy * 0.01;
            Pitch = Math.Max(-1.5, Math.Min(1.5, Pitch));
        }

        public void Zoom(int delta)
        {
            if (delta > 0)
            {
                Distance *= 0.9;
            }
            else
            {
                Distance *= 1.1;
            }
            Distance = Math.Max(50, Math.Min(2000, Distance));
        }
    }
}
