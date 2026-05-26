using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace anhedonia
{
    public class Icosahedron
    {
        public Vector2 Position; // X and Y in 2D screen
        public float Size;       // Scale factor
        public float Yaw, Pitch, Roll; // 3D rotations in radians
        public Color Color;
        public float ShrinkRate;

        public Vector2 Velocity = new Vector2(0, 0); //x and y movement per frame

        private Vector3[] vertices;
        private int[] indices;
        public List<Triangle> VisibleTriangles = new List<Triangle>();

        public Rectangle GetBoundingBox()
        {
            if (VisibleTriangles.Count == 0)
                return new Rectangle((int)Position.X, (int)Position.Y, 1, 1);

            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;

            foreach (var tri in VisibleTriangles)
            {
                minX = MathF.Min(minX, MathF.Min(tri.P0.X, MathF.Min(tri.P1.X, tri.P2.X)));
                minY = MathF.Min(minY, MathF.Min(tri.P0.Y, MathF.Min(tri.P1.Y, tri.P2.Y)));
                maxX = MathF.Max(maxX, MathF.Max(tri.P0.X, MathF.Max(tri.P1.X, tri.P2.X)));
                maxY = MathF.Max(maxY, MathF.Max(tri.P0.Y, MathF.Max(tri.P1.Y, tri.P2.Y)));
            }


            return new Rectangle(
                (int)MathF.Floor(minX),
                (int)MathF.Floor(minY),
                (int)MathF.Ceiling(maxX - minX),
                (int)MathF.Ceiling(maxY - minY)
            );
        }



        public Icosahedron(Vector2 position, float size, Color color, float shrinkrate)
        {
            Position = position;
            Size = size;
            Color = color;
            ShrinkRate = shrinkrate;
            Yaw = Pitch = Roll = 0;

            InitializeGeometry();
        }

        public void InitializeGeometry()
        {
            float t = (1.0f + (float)Math.Sqrt(5.0)) / 2.0f;

            vertices = new Vector3[]
            {
                new Vector3(-1,  t,  0), new Vector3( 1,  t,  0), new Vector3(-1, -t,  0), new Vector3( 1, -t,  0),
                new Vector3( 0, -1,  t), new Vector3( 0,  1,  t), new Vector3( 0, -1, -t), new Vector3( 0,  1, -t),
                new Vector3( t,  0, -1), new Vector3( t,  0,  1), new Vector3(-t,  0, -1), new Vector3(-t,  0,  1)
            };

            indices = new int[]
            {
                0,11,5,  0,5,1,  0,1,7,  0,7,10,  0,10,11,
                1,5,9,  5,11,4, 11,10,2, 10,7,6,  7,1,8,
                3,9,4,  3,4,2,  3,2,6,  3,6,8,  3,8,9,
                4,9,5,  2,4,11, 6,2,10, 8,6,7,  9,8,1
            };

            // Normalize and scale vertices
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = Vector3.Normalize(vertices[i]) * Size;
        }

        public void UpdateVisibleTriangles()
        {
            VisibleTriangles.Clear();

            Matrix rotation =
                Matrix.CreateRotationZ(Roll) *
                Matrix.CreateRotationX(Pitch) *
                Matrix.CreateRotationY(Yaw);

            Matrix transform = rotation;

            // Define a 3D light position (relative or global — your choice)
            Vector3 lightPos = new Vector3(0, 0, 5); // 5 units in front of the shape

            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 v0 = Vector3.Transform(vertices[indices[i]], transform);
                Vector3 v1 = Vector3.Transform(vertices[indices[i + 1]], transform);
                Vector3 v2 = Vector3.Transform(vertices[indices[i + 2]], transform);

                Vector3 normal = Vector3.Normalize(Vector3.Cross(v1 - v0, v2 - v0));
                Vector3 center = (v0 + v1 + v2) / 3f;

                if (Vector3.Dot(normal, Vector3.Forward) < 0) // Facing camera
                {


                    // ---- SHADING CALCULATION ----
                    Vector3 lightDir = Vector3.Normalize(new Vector3(0, 0, 1));
                    float rawShade = Vector3.Dot(normal, lightDir);
                    float shade = Math.Clamp(rawShade, 0f, 1f);

                    float ambient = 0.2f;
                    float finalShade = ambient + (1f - ambient) * shade;

                    // Ensure you're using a bright base color (not Color.Black)
                    Color baseColor = this.Color;

                    // Apply shading
                    byte r = (byte)(baseColor.R * finalShade);
                    byte g = (byte)(baseColor.G * finalShade);
                    byte b = (byte)(baseColor.B * finalShade);
                    Color shadedColor = new Color(r, g, b);

                    // Project to 2D screen space
                    Vector2 p0 = new Vector2(v0.X, -v0.Y) + Position;
                    Vector2 p1 = new Vector2(v1.X, -v1.Y) + Position;
                    Vector2 p2 = new Vector2(v2.X, -v2.Y) + Position;

                    VisibleTriangles.Add(new Triangle(p0, p1, p2, shadedColor));


                    // Temporary debug info collector
                    string s = $"Tri {i / 3}:\n";
                    s += $"  v0: {v0}\n";
                    s += $"  v1: {v1}\n";
                    s += $"  v2: {v2}\n";
                    s += $"  center: {center}\n";
                    s += $"  normal: {normal}\n";
                    s += $"  lightDir: {lightDir}\n";
                    s += $"  dot(normal, light): {rawShade:0.000}\n";
                    s += $"  finalShade: {finalShade:0.000}\n";
                    s += $"  shadedColor: R:{shadedColor.R} G:{shadedColor.G} B:{shadedColor.B}\n";
                }

            }
        }
    }

    public class Triangle
    {
        public Vector2 P0, P1, P2;
        public Color Color;

        public Triangle(Vector2 p0, Vector2 p1, Vector2 p2, Color color)
        {
            P0 = p0;
            P1 = p1;
            P2 = p2;
            Color = color;
        }
    }
}
