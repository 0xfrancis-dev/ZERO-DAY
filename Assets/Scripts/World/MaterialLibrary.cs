using System.Collections.Generic;
using UnityEngine;

namespace ZeroDay
{
    /// <summary>
    /// Materials for the SOC. Loads Assets/Resources/Materials/&lt;name&gt; (created by 'ZERO-DAY > Setup Project')
    /// so the shaders are guaranteed to be in builds; falls back to runtime-created Standard materials.
    /// </summary>
    public static class MaterialLibrary
    {
        public struct Def
        {
            public string name;
            public Color color;
            public Color emission;
            public float metallic;
            public float smoothness;

            public Def(string n, Color c, Color e, float m, float s)
            {
                name = n; color = c; emission = e; metallic = m; smoothness = s;
            }
        }

        static readonly Color None = Color.black;

        public static readonly Def[] Definitions =
        {
            new Def("ZD_Floor", new Color(0.05f, 0.08f, 0.12f), None, 0.4f, 0.65f),
            new Def("ZD_Wall", new Color(0.07f, 0.10f, 0.16f), None, 0.1f, 0.3f),
            new Def("ZD_Ceiling", new Color(0.03f, 0.05f, 0.08f), None, 0f, 0.2f),
            new Def("ZD_Metal", new Color(0.09f, 0.11f, 0.14f), None, 0.8f, 0.55f),
            new Def("ZD_Desk", new Color(0.11f, 0.15f, 0.21f), None, 0.2f, 0.45f),
            new Def("ZD_Chair", new Color(0.05f, 0.07f, 0.10f), None, 0.1f, 0.3f),
            new Def("ZD_Screen", new Color(0.02f, 0.05f, 0.08f), new Color(0f, 0.12f, 0.16f), 0f, 0.8f),
            new Def("ZD_Strip", new Color(0.6f, 0.85f, 1f), new Color(0.5f, 0.85f, 1.1f), 0f, 0.5f),
            new Def("ZD_GlowCyan", new Color(0f, 0.9f, 1f), new Color(0f, 1.2f, 1.5f), 0f, 0.5f),
            new Def("ZD_GlowGreen", new Color(0f, 0.9f, 0.46f), new Color(0f, 1.6f, 0.8f), 0f, 0.5f),
            new Def("ZD_GlowYellow", new Color(1f, 0.84f, 0f), new Color(1.6f, 1.3f, 0f), 0f, 0.5f),
            new Def("ZD_GlowRed", new Color(1f, 0.24f, 0.34f), new Color(1.8f, 0.3f, 0.4f), 0f, 0.5f)
        };

        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static Material Get(string name)
        {
            Material m;
            if (cache.TryGetValue(name, out m) && m != null) return m;

            m = Resources.Load<Material>("Materials/" + name);
            if (m == null)
            {
                foreach (Def d in Definitions)
                {
                    if (d.name != name) continue;
                    Shader sh = Shader.Find("Standard");
                    if (sh == null) sh = Shader.Find("Sprites/Default");
                    m = new Material(sh) { name = name };
                    Configure(m, d);
                    break;
                }
            }
            if (m == null) m = new Material(Shader.Find("Sprites/Default")) { name = name };
            cache[name] = m;
            return m;
        }

        /// <summary>Applies a definition to a Standard-shader material (used at runtime and by the editor setup).</summary>
        public static void Configure(Material m, Def d)
        {
            m.color = d.color;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", d.metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", d.smoothness);
            if (d.emission.maxColorComponent > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", d.emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
        }
    }
}
