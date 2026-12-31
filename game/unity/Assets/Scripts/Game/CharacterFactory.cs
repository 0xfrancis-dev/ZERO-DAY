using System.Collections.Generic;
using UnityEngine;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Game
{
    /// <summary>Materials made at run time and shared by colour, so hundreds of body parts cost only a few dozen materials.</summary>
    public static class RuntimeMaterials
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static Material Get(Color color, float smoothness = 0.25f, Color? emission = null)
        {
            string key = color.r.ToString("0.00") + color.g.ToString("0.00") + color.b.ToString("0.00") + smoothness.ToString("0.00") + (emission.HasValue ? "e" + emission.Value.r.ToString("0.00") + emission.Value.g.ToString("0.00") + emission.Value.b.ToString("0.00") : "");
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;
            m = New();
            m.color = color;
            Apply(m, smoothness, emission);
            Cache[key] = m;
            return m;
        }

        public static Material New()
        {
            Shader sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) { Debug.LogError("No usable lit shader found; add a material that uses the Standard shader to the scene so it is included in the build."); sh = Shader.Find("Sprites/Default"); }
            return new Material(sh);
        }

        public static void Apply(Material m, float smoothness, Color? emission)
        {
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
        }

        public static Color Hex(string hex)
        {
            if (string.IsNullOrEmpty(hex) || hex.Length != 7 || hex[0] != '#') return Color.white;
            float r = System.Convert.ToInt32(hex.Substring(1, 2), 16) / 255f, g = System.Convert.ToInt32(hex.Substring(3, 2), 16) / 255f, b = System.Convert.ToInt32(hex.Substring(5, 2), 16) / 255f;
            return new Color(r, g, b);
        }
    }

    /// <summary>
    /// Builds a human figure from primitives, from a CharacterDesign (engine data). The rig has pivot objects named ArmL, ArmR, LegL, LegR, Torso and Head
    /// so NpcAnimator and PedestrianWalker can animate it. This is a stylised, low-poly figure made in code, not a sculpted or scanned character model.
    /// An artist-made model can replace it: put a prefab at Resources/Models/&lt;id&gt; (see NpcAvatar).
    /// </summary>
    public static class CharacterFactory
    {
        public static Transform Build(CharacterDesign d, Transform parent, bool simple)
        {
            var root = new GameObject("Visual").transform;
            root.SetParent(parent, false);
            float k = d.Height / 1.75f, b = d.Build;
            Material skin = RuntimeMaterials.Get(RuntimeMaterials.Hex(d.SkinHex), 0.3f);
            Material hair = RuntimeMaterials.Get(RuntimeMaterials.Hex(d.HairHex), 0.45f);
            Material top = RuntimeMaterials.Get(RuntimeMaterials.Hex(d.TopHex), 0.15f);
            Material bottom = RuntimeMaterials.Get(RuntimeMaterials.Hex(d.BottomHex), 0.15f);
            Material shoe = RuntimeMaterials.Get(RuntimeMaterials.Hex(d.ShoeHex), 0.4f);
            Material sleeve = d.Jacket ? RuntimeMaterials.Get(RuntimeMaterials.Hex(d.JacketHex), 0.15f) : top;
            bool hood = d.Hair == HairStyle.Hood;

            // pelvis and torso
            Part(PrimitiveType.Cube, "Pelvis", root, V(0, 0.93f, 0, k), V3(0.34f * b, 0.18f, 0.21f * b, k), bottom);
            var torso = Part(PrimitiveType.Capsule, "Torso", root, V(0, 1.28f, 0, k), V3(0.38f * b, 0.28f, 0.23f * b, k), d.Jacket ? sleeve : top);
            if (d.Jacket && !simple) Part(PrimitiveType.Cube, "ShirtFront", root, V(0, 1.3f, 0.108f * b, k), V3(0.1f, 0.42f, 0.012f, k), top);

            // head, neck, hair
            Part(PrimitiveType.Capsule, "Neck", root, V(0, 1.56f, 0, k), V3(0.09f, 0.06f, 0.09f, k), skin);
            var head = Part(PrimitiveType.Sphere, "Head", root, V(0, 1.67f, 0, k), V3(0.2f, 0.23f, 0.21f, k), skin);
            if (!simple && !hood)
            {
                Part(PrimitiveType.Sphere, "EyeL", root, V(-0.045f, 1.685f, 0.095f, k), V3(0.028f, 0.02f, 0.02f, k), RuntimeMaterials.Get(new Color(0.04f, 0.04f, 0.05f)));
                Part(PrimitiveType.Sphere, "EyeR", root, V(0.045f, 1.685f, 0.095f, k), V3(0.028f, 0.02f, 0.02f, k), RuntimeMaterials.Get(new Color(0.04f, 0.04f, 0.05f)));
                Part(PrimitiveType.Sphere, "Nose", root, V(0, 1.655f, 0.105f, k), V3(0.03f, 0.04f, 0.03f, k), skin);
            }
            BuildHair(d, root, hair, k, simple);

            // arms: pivot at the shoulder, forearm pivot at the elbow
            for (int side = -1; side <= 1; side += 2)
            {
                string n = side < 0 ? "L" : "R";
                var arm = Pivot("Arm" + n, root, V(side * 0.235f * b, 1.5f, 0, k));
                Part(PrimitiveType.Capsule, "Upper", arm, V(0, -0.14f, 0, k), V3(0.085f * b, 0.14f, 0.085f * b, k), sleeve);
                var fore = Pivot("Fore" + n, arm, V(0, -0.29f, 0, k));
                Part(PrimitiveType.Capsule, "Lower", fore, V(0, -0.13f, 0, k), V3(0.07f * b, 0.13f, 0.07f * b, k), simple ? skin : (d.Jacket ? sleeve : skin));
                Part(PrimitiveType.Sphere, "Hand", fore, V(0, -0.27f, 0, k), V3(0.08f, 0.09f, 0.06f, k), skin);
                if (hood) Part(PrimitiveType.Sphere, "Glove", fore, V(0, -0.27f, 0, k), V3(0.085f, 0.095f, 0.065f, k), bottom);

                var leg = Pivot("Leg" + n, root, V(side * 0.09f * b, 0.88f, 0, k));
                Part(PrimitiveType.Capsule, "Thigh", leg, V(0, -0.2f, 0, k), V3(0.115f * b, 0.2f, 0.115f * b, k), bottom);
                var shin = Pivot("Shin" + n, leg, V(0, -0.42f, 0, k));
                Part(PrimitiveType.Capsule, "Calf", shin, V(0, -0.2f, 0, k), V3(0.09f * b, 0.2f, 0.09f * b, k), bottom);
                Part(PrimitiveType.Cube, "Foot", shin, V(0, -0.43f, 0.04f, k), V3(0.1f * b, 0.06f, 0.22f, k), shoe);
            }

            if (hood) BuildGhost(d, root, k);
            else if (!simple) BuildExtras(d, root, k, b, hair);
            return root;
        }

        private static void BuildHair(CharacterDesign d, Transform root, Material hair, float k, bool simple)
        {
            switch (d.Hair)
            {
                case HairStyle.Short:
                    Part(PrimitiveType.Sphere, "Hair", root, V(0, 1.715f, -0.012f, k), V3(0.215f, 0.17f, 0.225f, k), hair); break;
                case HairStyle.Cropped:
                    Part(PrimitiveType.Sphere, "Hair", root, V(0, 1.735f, -0.01f, k), V3(0.212f, 0.125f, 0.222f, k), hair); break;
                case HairStyle.Long:
                    Part(PrimitiveType.Sphere, "Hair", root, V(0, 1.715f, -0.012f, k), V3(0.218f, 0.17f, 0.228f, k), hair);
                    Part(PrimitiveType.Capsule, "HairBack", root, V(0, 1.57f, -0.075f, k), V3(0.2f, 0.17f, 0.07f, k), hair); break;
                case HairStyle.Bun:
                    Part(PrimitiveType.Sphere, "Hair", root, V(0, 1.715f, -0.012f, k), V3(0.216f, 0.17f, 0.226f, k), hair);
                    if (!simple) Part(PrimitiveType.Sphere, "Bun", root, V(0, 1.83f, -0.07f, k), V3(0.1f, 0.1f, 0.1f, k), hair); break;
            }
        }

        private static void BuildExtras(CharacterDesign d, Transform root, float k, float b, Material hair)
        {
            var dark = RuntimeMaterials.Get(new Color(0.05f, 0.05f, 0.06f), 0.5f);
            foreach (var a in d.Extras)
            {
                switch (a)
                {
                    case Accessory.Glasses:
                        Part(PrimitiveType.Cube, "GlassL", root, V(-0.05f, 1.685f, 0.1f, k), V3(0.07f, 0.05f, 0.01f, k), RuntimeMaterials.Get(new Color(0.05f, 0.07f, 0.1f), 0.8f));
                        Part(PrimitiveType.Cube, "GlassR", root, V(0.05f, 1.685f, 0.1f, k), V3(0.07f, 0.05f, 0.01f, k), RuntimeMaterials.Get(new Color(0.05f, 0.07f, 0.1f), 0.8f));
                        Part(PrimitiveType.Cube, "GlassBridge", root, V(0, 1.69f, 0.102f, k), V3(0.03f, 0.008f, 0.008f, k), dark); break;
                    case Accessory.Headset:
                        Part(PrimitiveType.Cube, "HeadBand", root, V(0, 1.775f, 0, k), V3(0.23f, 0.014f, 0.03f, k), dark);
                        Part(PrimitiveType.Cube, "EarL", root, V(-0.108f, 1.68f, 0, k), V3(0.035f, 0.07f, 0.06f, k), dark);
                        Part(PrimitiveType.Cube, "EarR", root, V(0.108f, 1.68f, 0, k), V3(0.035f, 0.07f, 0.06f, k), dark);
                        Part(PrimitiveType.Cube, "Mic", root, V(-0.09f, 1.63f, 0.07f, k), V3(0.012f, 0.012f, 0.09f, k), dark); break;
                    case Accessory.Lanyard:
                        Part(PrimitiveType.Cube, "Lanyard", root, V(0, 1.38f, 0.113f * b, k), V3(0.03f, 0.3f, 0.01f, k), RuntimeMaterials.Get(new Color(0.08f, 0.6f, 0.7f), 0.2f));
                        Part(PrimitiveType.Cube, "Badge", root, V(0, 1.2f, 0.116f * b, k), V3(0.07f, 0.1f, 0.008f, k), RuntimeMaterials.Get(new Color(0.9f, 0.92f, 0.95f), 0.3f)); break;
                    case Accessory.Tie:
                        Part(PrimitiveType.Cube, "Tie", root, V(0, 1.36f, 0.116f * b, k), V3(0.04f, 0.22f, 0.01f, k), RuntimeMaterials.Get(new Color(0.45f, 0.08f, 0.1f), 0.2f)); break;
                    case Accessory.Beard:
                        Part(PrimitiveType.Sphere, "Beard", root, V(0, 1.615f, 0.035f, k), V3(0.15f, 0.1f, 0.14f, k), hair); break;
                }
            }
        }

        /// <summary>GHOST: a hooded, faceless silhouette with two red points of light. No face, no identity.</summary>
        private static void BuildGhost(CharacterDesign d, Transform root, float k)
        {
            var cloth = RuntimeMaterials.Get(RuntimeMaterials.Hex(d.TopHex), 0.1f);
            Part(PrimitiveType.Sphere, "Hood", root, V(0, 1.69f, -0.015f, k), V3(0.27f, 0.3f, 0.29f, k), cloth);
            Part(PrimitiveType.Capsule, "Cowl", root, V(0, 1.5f, 0, k), V3(0.44f, 0.12f, 0.3f, k), cloth);
            Part(PrimitiveType.Sphere, "Void", root, V(0, 1.67f, 0.07f, k), V3(0.19f, 0.22f, 0.12f, k), RuntimeMaterials.Get(new Color(0.01f, 0.01f, 0.015f), 0f));
            var glow = RuntimeMaterials.Get(new Color(0.9f, 0.1f, 0.25f), 0.5f, new Color(1.6f, 0.15f, 0.3f));
            Part(PrimitiveType.Sphere, "GlintL", root, V(-0.04f, 1.69f, 0.125f, k), V3(0.018f, 0.012f, 0.012f, k), glow);
            Part(PrimitiveType.Sphere, "GlintR", root, V(0.04f, 1.69f, 0.125f, k), V3(0.018f, 0.012f, 0.012f, k), glow);
        }

        private static Vector3 V(float x, float y, float z, float k) { return new Vector3(x * k, y * k, z * k); }
        private static Vector3 V3(float x, float y, float z, float k) { return new Vector3(x * k, y * k, z * k); }

        private static Transform Pivot(string name, Transform parent, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        private static Transform Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.Destroy(go.GetComponent<Collider>());
            return go.transform;
        }
    }
}
