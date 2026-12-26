using System.Collections.Generic;

namespace ZeroDay.Engine.Presentation
{
    public enum HairStyle { Bald, Short, Long, Bun, Cropped, Hood }
    public enum Accessory { None, Glasses, Headset, Lanyard, Tie, Beard }

    /// <summary>The look of one person, as data. The Unity side turns it into a 3D figure; keeping it here makes it testable.</summary>
    public sealed class CharacterDesign
    {
        public string Id, DisplayName;
        public float Height;               // metres
        public float Build;                // 0.85 slim .. 1.2 broad
        public string SkinHex, HairHex, TopHex, BottomHex, ShoeHex;
        public HairStyle Hair;
        public Accessory[] Extras;
        public bool Jacket;                // an open jacket over the top
        public string JacketHex;
        public bool Glow;                  // GHOST only: a faint red edge glow
    }

    public static class CharacterDesigns
    {
        private static readonly Dictionary<string, CharacterDesign> All = new Dictionary<string, CharacterDesign>
        {
            { "maya", new CharacterDesign { Id = "maya", DisplayName = "Maya Okafor", Height = 1.68f, Build = 0.92f, SkinHex = "#7A5240", HairHex = "#14100E", TopHex = "#168A91", BottomHex = "#20252E", ShoeHex = "#0B0C10",
                Hair = HairStyle.Bun, Extras = new[] { Accessory.Lanyard, Accessory.Glasses } } },
            { "elias", new CharacterDesign { Id = "elias", DisplayName = "Elias Reed", Height = 1.82f, Build = 1.08f, SkinHex = "#B88566", HairHex = "#3B2A1C", TopHex = "#8C6114", BottomHex = "#2A2A30", ShoeHex = "#17120E",
                Hair = HairStyle.Cropped, Extras = new[] { Accessory.Headset, Accessory.Lanyard, Accessory.Beard } } },
            { "shaw", new CharacterDesign { Id = "shaw", DisplayName = "Director Evelyn Shaw", Height = 1.74f, Build = 0.95f, SkinHex = "#8C6048", HairHex = "#C9C9CF", TopHex = "#E8E8EE", BottomHex = "#15151C", ShoeHex = "#0A0A0E",
                Hair = HairStyle.Short, Jacket = true, JacketHex = "#1A1A24", Extras = new[] { Accessory.None } } },
            { "daniel", new CharacterDesign { Id = "daniel", DisplayName = "Daniel Carter", Height = 1.78f, Build = 1.0f, SkinHex = "#5C3D2E", HairHex = "#0E0B0A", TopHex = "#474D61", BottomHex = "#22252B", ShoeHex = "#101114",
                Hair = HairStyle.Short, Extras = new[] { Accessory.Tie, Accessory.Lanyard } } },
            { "ghost", new CharacterDesign { Id = "ghost", DisplayName = "GHOST", Height = 1.85f, Build = 1.0f, SkinHex = "#050506", HairHex = "#050506", TopHex = "#0B0B10", BottomHex = "#0B0B10", ShoeHex = "#050506",
                Hair = HairStyle.Hood, Glow = true, Extras = new[] { Accessory.None } } },
        };

        public static IEnumerable<string> Ids { get { return All.Keys; } }

        public static bool TryGet(string id, out CharacterDesign design) { return All.TryGetValue((id ?? "").ToLowerInvariant(), out design); }

        /// <summary>Background people on the street and in the lobby: a varied, deterministic set so the crowd does not repeat obviously.</summary>
        public static CharacterDesign Pedestrian(int seed)
        {
            string[] skins = { "#F0C8A8", "#D9A57F", "#B88566", "#8C6048", "#6B4636", "#4A2F24" };
            string[] hair = { "#0E0B0A", "#2A1D14", "#4A3322", "#7A5A32", "#B8A890", "#8A2A1E" };
            string[] tops = { "#2E3A59", "#5A2E3A", "#2F5A45", "#6B6B73", "#1F4E79", "#7A5C2E", "#3A3A44", "#8A3B3B" };
            string[] bottoms = { "#20252E", "#2B2B33", "#3B3F4A", "#1A2A3A" };
            var r = new System.Random(seed * 7919 + 13);
            return new CharacterDesign
            {
                Id = "pedestrian" + seed, DisplayName = "Passer-by", Height = 1.58f + (float)r.NextDouble() * 0.30f, Build = 0.88f + (float)r.NextDouble() * 0.3f,
                SkinHex = skins[r.Next(skins.Length)], HairHex = hair[r.Next(hair.Length)], TopHex = tops[r.Next(tops.Length)], BottomHex = bottoms[r.Next(bottoms.Length)], ShoeHex = "#0C0C10",
                Hair = (HairStyle)r.Next(0, 5), Jacket = r.Next(3) == 0, JacketHex = "#22262E", Extras = new[] { Accessory.None }
            };
        }
    }
}
