using UnityEngine;
using static UnityEngine.Mathf;

internal static class Starlight
{
    internal static Material Create()
    {
        var sky = new Material(Resources.Load<Shader>("Starlight"));
        // La Palma. A fixed summer sky at 18h local sidereal time puts Sagittarius
        // on the south meridian and the Great Rift rising towards Cygnus.
        const float latitude = 28.76f * Deg2Rad;
        const float siderealHours = 18;
        sky.SetVector("_Observatory", new Vector4(Sin(latitude), Cos(latitude), siderealHours / 24, 0));
        sky.SetTexture("_Stars", Resources.Load<Texture2D>("starmap_2020_4k"));
        sky.SetTexture("_Orbits", Orbits());
        var clouds=Turbulence();
        sky.SetTexture("_Turbulence",clouds);
        Shader.SetGlobalTexture("_DriftNoise",clouds);
        return sky;
    }

    // Tileable value noise for cirrus, coronal streamers and incandescent gas.
    // Keep the game's Random.state independent of the sky.
    static Texture2D Turbulence()
    {
        var texture = new Texture2D(256, 256, TextureFormat.R8, true, true) {
            name = "Stellar turbulence", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear
        };
        var bytes = new byte[256 * 256];
        new System.Random(14355).NextBytes(bytes);
        texture.SetPixelData(bytes, 0);
        texture.Apply(true, true);
        return texture;
    }

    // Integrate the Schwarzschild light paths once. Each column is a different
    // impact parameter. Across its rows store inverse radius by angle in the
    // orbital plane for three successive crossings of a thin accretion disk.
    // The final channel gives the angular deflection of escaping starlight.
    static Texture2D Orbits()
    {
        const int columns = 1025, steps = 128;
        const double h = System.Math.PI / steps;
        const double critical = 2.598076211353316; // 3 sqrt(3) / 2 Schwarzschild radii
        var texture = new Texture2D(columns, steps + 1, TextureFormat.RGBAHalf, false, true) {
            name = "Photon orbits", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
        var samples = new ushort[columns * (steps + 1) * 4];
        var path = new ushort[3 * steps + 1];
        static double Acceleration(double u) => u * (1.5 * u - 1);
        for (int x = 0; x < columns; ++x)
        {
            // Quadratic spacing on either side of the photon sphere resolves
            // the rapidly thinning higher-order images without a giant table.
            double q = 4.0 * x / (columns - 1) - 1;
            double b = critical * (1 + q * System.Math.Abs(q));
            double u = 0, v = 1 / System.Math.Max(b, .001);
            ushort deflection = 0;
            for (int i = 1; i < path.Length; ++i)
            {
                // Fourth-order Runge-Kutta, u = 1/r and v = du/d(angle).
                double a1 = Acceleration(u), v2 = v + .5*h*a1;
                double a2 = Acceleration(u + .5*h*v), v3 = v + .5*h*a2;
                double a3 = Acceleration(u + .5*h*v2), v4 = v + h*a3;
                double a4 = Acceleration(u + h*v3);
                double du = (h/6)*(v + 2*(v2 + v3) + v4);
                u += du;
                v += (h/6)*(a1 + 2*(a2 + a3) + a4);
                if (u <= 0 || u >= 1)
                {
                    if (u <= 0)
                        deflection = FloatToHalf((float)(h * (i - u / du - steps)));
                    // Continue captured paths at the horizon, escaped ones at infinity.
                    System.Array.Fill(path, u <= 0 ? (ushort)0 : FloatToHalf(1), i, path.Length - i);
                    break;
                }
                path[i] = FloatToHalf((float)u);
            }
            for (int y = 0; y <= steps; ++y)
            {
                int offset = (y * columns + x) * 4;
                samples[offset] = path[y];
                samples[offset + 1] = path[y + steps];
                samples[offset + 2] = path[y + steps * 2];
                samples[offset + 3] = deflection;
            }
        }
        texture.SetPixelData(samples, 0);
        texture.Apply(false, true);
        return texture;
    }
}
