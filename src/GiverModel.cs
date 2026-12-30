using System;
using System.Collections.Generic;

// The MC Giver's shape: a hand-held card terminal with a big coin on top. Plain numbers only, so it can also be drawn outside the game.
// Units are metres. y is up, -z faces the player, the hand holds the grip below y = 0.
public class GiverModel
{
    public class Paint
    {
        public float R, G, B, Glow;
        public Paint(float r, float g, float b, float glow) { R = r; G = g; B = b; Glow = glow; }
    }

    public static readonly Paint[] Paints =
    {
        new Paint(0.07f, 0.07f, 0.08f, 0f),    // 0 rubber
        new Paint(0.86f, 0.85f, 0.82f, 0f),    // 1 off-white
        new Paint(0.98f, 0.55f, 0.08f, 0f),    // 2 orange
        new Paint(1.00f, 0.76f, 0.16f, 0.35f), // 3 gold
        new Paint(0.25f, 0.26f, 0.28f, 0f),    // 4 dark
        new Paint(0.25f, 1.00f, 0.75f, 1f),    // 5 screen light
    };

    // Colliders: centre x,y,z then size x,y,z.
    public static readonly float[][] Boxes =
    {
        new float[] { 0f, -0.15f, 0f, 0.12f, 0.32f, 0.12f },
        new float[] { 0f, 0.16f, 0f, 0.24f, 0.34f, 0.12f },
        new float[] { 0f, 0.40f, 0f, 0.20f, 0.16f, 0.05f },
    };

    const float shiftZ = 0f;

    public GiverModel()
    {
        for (int i = 0; i < Triangles.Length; i++) Triangles[i] = new List<int>();

        // Grip
        Bevel(0, 0f, -0.145f, 0f, 0.115f, 0.31f, 0.115f, 0.025f);
        for (int i = 0; i < 4; i++) Bevel(0, 0f, -0.235f + i * 0.05f, 0f, 0.128f, 0.018f, 0.128f, 0.008f);
        Bevel(2, 0f, -0.30f, 0f, 0.13f, 0.03f, 0.13f, 0.01f);

        // Case with an orange band, screen and buttons on the player's side
        Bevel(1, 0f, 0.16f, 0f, 0.24f, 0.34f, 0.10f, 0.02f);
        Bevel(2, 0f, 0.005f, 0f, 0.25f, 0.04f, 0.11f, 0.012f);
        Bevel(4, 0f, 0.25f, -0.048f, 0.20f, 0.12f, 0.02f, 0.006f);
        Bevel(5, 0f, 0.25f, -0.056f, 0.17f, 0.09f, 0.012f, 0.004f);
        for (int row = 0; row < 3; row++)
            for (int column = -1; column <= 1; column++)
                Bevel(row == 0 && column == 1 ? 2 : 4, column * 0.062f, 0.065f + row * 0.045f, -0.052f, 0.044f, 0.028f, 0.018f, 0.005f);

        // The other side: a coin sign, for the one who gets the MC
        Coin(0f, 0.17f, 0.050f, 0.062f, 0.075f);

        // Coin sticking out of the slot on top
        Bevel(4, 0f, 0.332f, 0f, 0.22f, 0.022f, 0.06f, 0.006f);
        Coin(0f, 0.385f, 0f, 0.014f, 0.095f);
        Coin(0f, 0.385f, 0f, -0.014f, 0.095f);
    }

    // Gold disc with a raised rim and a bar in the middle, showing towards z1.
    void Coin(float x, float y, float z0, float z1, float r)
    {
        float s = Math.Sign(z1 - z0);
        Tube(3, x, y, r, z0, z1);
        const int Parts = 20;
        for (int i = 0; i < Parts; i++)
        {
            double a = 2 * Math.PI * i / Parts;
            Tube(2, x + (float)Math.Cos(a) * r * 0.86f, y + (float)Math.Sin(a) * r * 0.86f, r * 0.10f, z1, z1 + s * 0.005f);
        }
        Bevel(2, x, y, z1 + s * 0.002f, r * 0.26f, r * 0.95f, 0.010f, 0.003f);
    }

    public readonly List<float> Vertices = new List<float>();
    public readonly List<float> Normals = new List<float>();
    public readonly List<int>[] Triangles = new List<int>[Paints.Length];

    int Vertex(float x, float y, float z, float nx, float ny, float nz)
    {
        float l = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
        Vertices.Add(x); Vertices.Add(y); Vertices.Add(z + shiftZ);
        Normals.Add(nx / l); Normals.Add(ny / l); Normals.Add(nz / l);
        return Vertices.Count / 3 - 1;
    }

    // Winds the triangle so its front matches its normals (Unity draws clockwise faces).
    void Triangle(int paint, int a, int b, int c)
    {
        List<float> v = Vertices, n = Normals;
        float ux = v[b * 3] - v[a * 3], uy = v[b * 3 + 1] - v[a * 3 + 1], uz = v[b * 3 + 2] - v[a * 3 + 2];
        float wx = v[c * 3] - v[a * 3], wy = v[c * 3 + 1] - v[a * 3 + 1], wz = v[c * 3 + 2] - v[a * 3 + 2];
        float d = (uy * wz - uz * wy) * (n[a * 3] + n[b * 3] + n[c * 3])
            + (uz * wx - ux * wz) * (n[a * 3 + 1] + n[b * 3 + 1] + n[c * 3 + 1])
            + (ux * wy - uy * wx) * (n[a * 3 + 2] + n[b * 3 + 2] + n[c * 3 + 2]);
        Triangles[paint].Add(a);
        Triangles[paint].Add(d >= 0 ? b : c);
        Triangles[paint].Add(d >= 0 ? c : b);
    }

    void Quad(int paint, float[] a, float[] b, float[] c, float[] d, float nx, float ny, float nz)
    {
        int i = Vertex(a[0], a[1], a[2], nx, ny, nz), j = Vertex(b[0], b[1], b[2], nx, ny, nz);
        int k = Vertex(c[0], c[1], c[2], nx, ny, nz), l = Vertex(d[0], d[1], d[2], nx, ny, nz);
        Triangle(paint, i, j, k);
        Triangle(paint, i, k, l);
    }

    // Box with cut edges and corners.
    void Bevel(int paint, float cx, float cy, float cz, float sx, float sy, float sz, float cut)
    {
        float[] h = { sx / 2, sy / 2, sz / 2 }, centre = { cx, cy, cz };
        // Corner point that lies on the face of the given axis.
        Func<int, int[], float[]> P = (axis, sign) =>
        {
            float[] p = new float[3];
            for (int i = 0; i < 3; i++) p[i] = centre[i] + sign[i] * (i == axis ? h[i] : h[i] - cut);
            return p;
        };
        for (int a = 0; a < 3; a++)
        {
            int b = (a + 1) % 3, c = (a + 2) % 3;
            foreach (int s in new[] { -1, 1 })
            {
                float[] n = new float[3];
                n[a] = s;
                Quad(paint, P(a, Sign(a, s, b, -1, c, -1)), P(a, Sign(a, s, b, 1, c, -1)), P(a, Sign(a, s, b, 1, c, 1)), P(a, Sign(a, s, b, -1, c, 1)), n[0], n[1], n[2]);
                foreach (int t in new[] { -1, 1 })
                {
                    float[] e = new float[3];
                    e[a] = s; e[b] = t;
                    Quad(paint, P(a, Sign(a, s, b, t, c, -1)), P(a, Sign(a, s, b, t, c, 1)), P(b, Sign(a, s, b, t, c, 1)), P(b, Sign(a, s, b, t, c, -1)), e[0], e[1], e[2]);
                }
            }
        }
        for (int i = 0; i < 8; i++)
        {
            int[] s = { (i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1 };
            int[] v = new int[3];
            for (int a = 0; a < 3; a++) { float[] p = P(a, s); v[a] = Vertex(p[0], p[1], p[2], s[0], s[1], s[2]); }
            Triangle(paint, v[0], v[1], v[2]);
        }
    }

    static int[] Sign(int a, int sa, int b, int sb, int c, int sc)
    {
        int[] s = new int[3];
        s[a] = sa; s[b] = sb; s[c] = sc;
        return s;
    }

    // Round button pointing along z.
    void Tube(int paint, float x, float y, float r, float z0, float z1)
    {
        const int Sides = 16;
        float side = Math.Sign(z1 - z0);
        int middle = Vertex(x, y, z1, 0, 0, side);
        for (int i = 0; i < Sides; i++)
        {
            float[] c = new float[2], s = new float[2];
            for (int k = 0; k < 2; k++) { double t = 2 * Math.PI * (i + k) / Sides; c[k] = (float)Math.Cos(t); s[k] = (float)Math.Sin(t); }
            int a = Vertex(x + c[0] * r, y + s[0] * r, z0, c[0], s[0], 0), b = Vertex(x + c[1] * r, y + s[1] * r, z0, c[1], s[1], 0);
            int d = Vertex(x + c[0] * r, y + s[0] * r, z1, c[0], s[0], 0), e = Vertex(x + c[1] * r, y + s[1] * r, z1, c[1], s[1], 0);
            Triangle(paint, a, b, e);
            Triangle(paint, a, e, d);
            Triangle(paint, middle, Vertex(x + c[0] * r, y + s[0] * r, z1, 0, 0, side), Vertex(x + c[1] * r, y + s[1] * r, z1, 0, 0, side));
        }
    }
}
