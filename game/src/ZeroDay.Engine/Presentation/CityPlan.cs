using System;
using System.Collections.Generic;

namespace ZeroDay.Engine.Presentation
{
    public struct CityBuilding { public float X, Z, Width, Depth, Height; public int Style; }
    public struct CityLamp { public float X, Z; }
    public struct CityRect { public float X, Z, Width, Depth; }

    /// <summary>
    /// Lays out the fictional city district west of the NEXUS plaza: one long avenue, cross streets, sidewalks and a seeded set of buildings.
    /// Pure data (no Unity), so the layout rules can be tested: nothing overlaps, nothing blocks a road, everything stays inside the district.
    /// World coordinates match the Unity scene (+x east, +z north); the plaza gate faces this district at x = -63.
    /// </summary>
    public sealed class CityPlan
    {
        public const float MinX = -203f, MaxX = -66f, HalfZ = 76f;
        public const float AvenueHalfWidth = 5f, CrossHalfWidth = 4f, Sidewalk = 3f;
        public static readonly float[] CrossStreetX = { -92f, -134f, -176f };
        public const int StyleCount = 4;

        public readonly List<CityBuilding> Buildings = new List<CityBuilding>();
        public readonly List<CityLamp> Lamps = new List<CityLamp>();
        public readonly List<CityRect> Roads = new List<CityRect>();

        public static CityPlan Generate(int seed)
        {
            var plan = new CityPlan();
            var rnd = new Random(seed);

            // roads
            plan.Roads.Add(new CityRect { X = (MinX + MaxX) / 2f, Z = 0f, Width = MaxX - MinX, Depth = AvenueHalfWidth * 2f });
            foreach (float cx in CrossStreetX)
                plan.Roads.Add(new CityRect { X = cx, Z = 0f, Width = CrossHalfWidth * 2f, Depth = HalfZ * 2f });

            // building zones: between the avenue (plus sidewalk) and the district edge, split by the cross streets
            var xEdges = new List<float> { MaxX };
            foreach (float cx in CrossStreetX) { xEdges.Add(cx + CrossHalfWidth + Sidewalk); xEdges.Add(cx - CrossHalfWidth - Sidewalk); }
            xEdges.Add(MinX);
            // xEdges is [MaxX, c1+, c1-, c2+, c2-, c3+, c3-, MinX]; pair them as (east edge, west edge)
            for (int i = 0; i + 1 < xEdges.Count; i += 2)
            {
                float east = xEdges[i], west = xEdges[i + 1];
                if (east - west < 10f) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    float zNear = side * (AvenueHalfWidth + Sidewalk), zFar = side * (HalfZ - 1f);
                    FillZone(plan, rnd, west, east, Math.Min(zNear, zFar), Math.Max(zNear, zFar));
                }
            }

            // street lights along both sides of the avenue every 18 m
            for (float x = MaxX - 6f; x > MinX + 4f; x -= 18f)
            {
                if (!InCrossStreet(x)) plan.Lamps.Add(new CityLamp { X = x, Z = AvenueHalfWidth + 1f });
                if (!InCrossStreet(x - 9f)) plan.Lamps.Add(new CityLamp { X = x - 9f, Z = -AvenueHalfWidth - 1f });
            }
            return plan;
        }

        private static void FillZone(CityPlan plan, Random rnd, float x0, float x1, float z0, float z1)
        {
            // cut the zone into lots roughly 16-26 m wide and deep, then inset each lot to leave alleys between buildings
            float lotW = (x1 - x0) / Math.Max(1, (int)Math.Round((x1 - x0) / 16f));
            float lotD = (z1 - z0) / Math.Max(1, (int)Math.Round((z1 - z0) / 18f));
            for (float x = x0; x < x1 - 1f; x += lotW)
                for (float z = z0; z < z1 - 1f; z += lotD)
                {
                    if (rnd.NextDouble() < 0.12) continue;                       // an occasional empty lot (a car park or plaza)
                    float inset = 1.2f + (float)rnd.NextDouble() * 1.8f;
                    float w = lotW - inset * 2f, d = lotD - inset * 2f;
                    if (w < 6f || d < 6f) continue;
                    float h = 9f + (float)Math.Pow(rnd.NextDouble(), 1.7) * 52f;   // many mid-rise, a few towers
                    h = Math.Min(h, 12f + Math.Min(w, d) * 3.2f);                  // slender footprints do not become needles
                    plan.Buildings.Add(new CityBuilding { X = x + lotW / 2f, Z = z + lotD / 2f, Width = w, Depth = d, Height = h, Style = rnd.Next(StyleCount) });
                }
        }

        public static bool InCrossStreet(float x)
        {
            foreach (float cx in CrossStreetX) if (Math.Abs(x - cx) < CrossHalfWidth + 1f) return true;
            return false;
        }

        public bool Overlaps(CityBuilding a, CityBuilding b)
        {
            return Math.Abs(a.X - b.X) < (a.Width + b.Width) / 2f && Math.Abs(a.Z - b.Z) < (a.Depth + b.Depth) / 2f;
        }

        /// <summary>True when the footprint touches the avenue or a cross street (sidewalks are included when <paramref name="withSidewalk"/>).</summary>
        public static bool OnRoad(CityBuilding b, bool withSidewalk)
        {
            float pad = withSidewalk ? Sidewalk : 0f;
            if (Math.Abs(b.Z) - b.Depth / 2f < AvenueHalfWidth + pad) return true;
            foreach (float cx in CrossStreetX)
                if (Math.Abs(b.X - cx) < b.Width / 2f + CrossHalfWidth + pad) return true;
            return false;
        }
    }
}
