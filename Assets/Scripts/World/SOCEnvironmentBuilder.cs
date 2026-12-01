using System.Collections.Generic;
using UnityEngine;

namespace ZeroDay
{
    public class SOCEnvironment
    {
        public Transform root;
        public Vector3 playerStart;
        public Interactable terminal;
        public List<Interactable> racks = new List<Interactable>();
        public List<Renderer> statusLeds = new List<Renderer>();

        static MaterialPropertyBlock block;

        /// <summary>Tints every rack LED to the current system status (dashboard status changes in the world).</summary>
        public void SetStatusColor(Color c)
        {
            if (block == null) block = new MaterialPropertyBlock();
            foreach (Renderer r in statusLeds)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_Color", c);
                block.SetColor("_EmissionColor", c * 1.6f);
                r.SetPropertyBlock(block);
            }
        }
    }

    /// <summary>Builds the Security Operations Center from primitives. Dark navy room, server racks, monitors, cyan lighting.</summary>
    public static class SOCEnvironmentBuilder
    {
        const float W = 16f, D = 12f, H = 3.6f;

        public static SOCEnvironment Build(Transform parent)
        {
            var env = new SOCEnvironment();
            var root = new GameObject("SOC Environment").transform;
            root.SetParent(parent, false);
            env.root = root;
            env.playerStart = new Vector3(0f, 0.05f, -0.8f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.07f, 0.10f, 0.15f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.fogColor = new Color(0.02f, 0.04f, 0.07f);

            BuildShell(root);
            BuildLighting(root);
            BuildWorkstation(root, env);
            BuildServerRacks(root, env);
            BuildWallScreens(root);
            BuildFurniture(root);
            return env;
        }

        // ------------------------------------------------------------ primitives

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, string mat, bool collider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get(mat);
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        static Light PointLight(Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        // ------------------------------------------------------------ room

        static void BuildShell(Transform root)
        {
            Box("Floor", root, new Vector3(0f, -0.1f, 0f), new Vector3(W + 1f, 0.2f, D + 1f), "ZD_Floor");
            Box("Ceiling", root, new Vector3(0f, H + 0.1f, 0f), new Vector3(W + 1f, 0.2f, D + 1f), "ZD_Ceiling");
            Box("Wall North", root, new Vector3(0f, H / 2f, D / 2f + 0.2f), new Vector3(W + 1f, H, 0.4f), "ZD_Wall");
            Box("Wall South", root, new Vector3(0f, H / 2f, -D / 2f - 0.2f), new Vector3(W + 1f, H, 0.4f), "ZD_Wall");
            Box("Wall East", root, new Vector3(W / 2f + 0.2f, H / 2f, 0f), new Vector3(0.4f, H, D + 1f), "ZD_Wall");
            Box("Wall West", root, new Vector3(-W / 2f - 0.2f, H / 2f, 0f), new Vector3(0.4f, H, D + 1f), "ZD_Wall");

            // cyan guide lines in the floor
            Box("Floor Line L", root, new Vector3(-3.2f, 0.005f, 0f), new Vector3(0.05f, 0.01f, D - 0.6f), "ZD_GlowCyan", false);
            Box("Floor Line R", root, new Vector3(3.2f, 0.005f, 0f), new Vector3(0.05f, 0.01f, D - 0.6f), "ZD_GlowCyan", false);

            // "NEXUS" sign on the south wall (behind the player's start)
            var anchor = new GameObject("Sign Anchor").transform;
            anchor.SetParent(root, false);
            anchor.localPosition = new Vector3(0f, 2.5f, -D / 2f + 0.01f);
            anchor.localRotation = Quaternion.LookRotation(Vector3.back);
            WorldMonitor.Create(anchor, new Vector2(6f, 0.9f), WorldMonitor.Kind.Sign, "", "NEXUS // SECURITY OPERATIONS CENTER");
        }

        static void BuildLighting(Transform root)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = -6f + i * 4f;
                Box("Ceiling Strip " + i, root, new Vector3(x, H - 0.03f, 0f), new Vector3(0.25f, 0.04f, 9f), "ZD_Strip", false);
                PointLight(root, new Vector3(x, H - 0.5f, -2.5f), new Color(0.55f, 0.82f, 1f), 0.9f, 8f);
                PointLight(root, new Vector3(x, H - 0.5f, 2.5f), new Color(0.55f, 0.82f, 1f), 0.9f, 8f);
            }
            PointLight(root, new Vector3(0f, 1.9f, 1.0f), UiPalette.Cyan, 1.1f, 5f);       // monitor glow over the desk
            PointLight(root, new Vector3(0f, 2.2f, 5.0f), UiPalette.ElectricBlue, 1.0f, 6f); // wall display glow
        }

        // ------------------------------------------------------------ workstation

        static void BuildWorkstation(Transform root, SOCEnvironment env)
        {
            Transform ws = new GameObject("Main Workstation").transform;
            ws.SetParent(root, false);

            Box("Desk Top", ws, new Vector3(0f, 0.74f, 1.6f), new Vector3(4.6f, 0.08f, 1.2f), "ZD_Desk");
            Box("Desk Side L", ws, new Vector3(-2.2f, 0.37f, 1.6f), new Vector3(0.08f, 0.74f, 1.1f), "ZD_Metal");
            Box("Desk Side R", ws, new Vector3(2.2f, 0.37f, 1.6f), new Vector3(0.08f, 0.74f, 1.1f), "ZD_Metal");
            Box("Desk Back", ws, new Vector3(0f, 0.37f, 2.15f), new Vector3(4.4f, 0.74f, 0.05f), "ZD_Metal");

            Vector3 viewer = new Vector3(0f, 1.6f, -0.8f);
            float[] xs = { -1.5f, 0f, 1.5f };
            WorldMonitor.Kind[] kinds = { WorldMonitor.Kind.Log, WorldMonitor.Kind.Terminal, WorldMonitor.Kind.Network };
            string[] heads = { "EVENT LOG", "TERMINAL", "NETWORK" };

            for (int i = 0; i < 3; i++)
            {
                Vector3 pos = new Vector3(xs[i], 1.3f, 1.95f);
                var mon = new GameObject("Monitor " + heads[i]).transform;
                mon.SetParent(ws, false);
                mon.localPosition = pos;
                mon.rotation = Quaternion.LookRotation(pos - viewer);

                Box("Stand", ws, new Vector3(xs[i], 0.9f, 2.0f), new Vector3(0.12f, 0.3f, 0.1f), "ZD_Metal");
                GameObject bezel = Box("Bezel", mon, Vector3.zero, new Vector3(1.2f, 0.7f, 0.05f), "ZD_Metal");

                var anchor = new GameObject("Screen Anchor").transform;
                anchor.SetParent(mon, false);
                anchor.localPosition = new Vector3(0f, 0f, -0.027f);
                anchor.localRotation = Quaternion.identity;
                WorldMonitor.Create(anchor, new Vector2(1.12f, 0.62f), kinds[i], heads[i]);

                if (kinds[i] == WorldMonitor.Kind.Terminal)
                {
                    var it = mon.gameObject.AddComponent<Interactable>();
                    it.prompt = "[E]  ACCESS TERMINAL";
                    env.terminal = it;

                    GameObject kb = Box("Keyboard", ws, new Vector3(xs[i], 0.8f, 1.25f), new Vector3(0.7f, 0.03f, 0.22f), "ZD_Metal");
                    kb.transform.SetParent(mon, true);   // clicking the keyboard also opens the terminal
                }
            }
        }

        // ------------------------------------------------------------ server racks

        static void BuildServerRacks(Transform root, SOCEnvironment env)
        {
            Transform racks = new GameObject("Server Racks").transform;
            racks.SetParent(root, false);

            for (int i = 0; i < 5; i++)
            {
                float z = -4f + i * 2f;
                GameObject rack = Box("Rack " + (i + 1), racks, new Vector3(-7.2f, 1.15f, z), new Vector3(1.0f, 2.3f, 0.9f), "ZD_Metal");
                var it = rack.AddComponent<Interactable>();
                it.prompt = "[E]  INSPECT SERVER RACK 0" + (i + 1);
                env.racks.Add(it);

                Box("Rack Face " + (i + 1), racks, new Vector3(-6.69f, 1.15f, z), new Vector3(0.02f, 2.0f, 0.75f), "ZD_Screen", false);
                for (int row = 0; row < 8; row++)
                {
                    for (int col = 0; col < 2; col++)
                    {
                        GameObject led = Box("LED", racks, new Vector3(-6.67f, 0.45f + row * 0.22f, z - 0.25f + col * 0.5f),
                                             new Vector3(0.03f, 0.04f, 0.04f), "ZD_GlowGreen", false);
                        env.statusLeds.Add(led.GetComponent<Renderer>());
                    }
                }
            }
        }

        // ------------------------------------------------------------ wall screens

        static void BuildWallScreens(Transform root)
        {
            // large dashboard on the north wall
            Box("Wall Display Frame", root, new Vector3(0f, 2.0f, D / 2f - 0.05f), new Vector3(6.0f, 2.6f, 0.1f), "ZD_Metal", false);
            var big = new GameObject("Wall Display Anchor").transform;
            big.SetParent(root, false);
            big.localPosition = new Vector3(0f, 2.0f, D / 2f - 0.105f);
            big.localRotation = Quaternion.identity;
            WorldMonitor.Create(big, new Vector2(5.8f, 2.4f), WorldMonitor.Kind.Dashboard, "NEXUS // SYSTEM OVERVIEW");

            // two screens on the east wall
            WorldMonitor.Kind[] kinds = { WorldMonitor.Kind.Network, WorldMonitor.Kind.Log };
            string[] heads = { "NETWORK MAP", "SECURITY EVENTS" };
            for (int i = 0; i < 2; i++)
            {
                float z = -2.2f + i * 4.4f;
                Box("East Frame " + i, root, new Vector3(W / 2f - 0.05f, 1.9f, z), new Vector3(0.1f, 1.7f, 3.0f), "ZD_Metal", false);
                var a = new GameObject("East Anchor " + i).transform;
                a.SetParent(root, false);
                a.localPosition = new Vector3(W / 2f - 0.105f, 1.9f, z);
                a.localRotation = Quaternion.LookRotation(Vector3.right);
                WorldMonitor.Create(a, new Vector2(2.8f, 1.5f), kinds[i], heads[i]);
            }
        }

        // ------------------------------------------------------------ furniture

        static void BuildFurniture(Transform root)
        {
            Transform f = new GameObject("Furniture").transform;
            f.SetParent(root, false);
            Vector3[] spots = { new Vector3(-2.6f, 0f, 0.4f), new Vector3(2.7f, 0f, 0.0f), new Vector3(4.5f, 0f, -3.5f) };
            float[] yaws = { 160f, 200f, 120f };
            for (int i = 0; i < spots.Length; i++)
            {
                var chair = new GameObject("Chair " + i).transform;
                chair.SetParent(f, false);
                chair.localPosition = spots[i];
                chair.localRotation = Quaternion.Euler(0f, yaws[i], 0f);
                Box("Seat", chair, new Vector3(0f, 0.48f, 0f), new Vector3(0.5f, 0.07f, 0.5f), "ZD_Chair");
                Box("Back", chair, new Vector3(0f, 0.82f, -0.22f), new Vector3(0.5f, 0.6f, 0.07f), "ZD_Chair");
                Box("Pole", chair, new Vector3(0f, 0.24f, 0f), new Vector3(0.07f, 0.48f, 0.07f), "ZD_Metal");
                Box("Base", chair, new Vector3(0f, 0.04f, 0f), new Vector3(0.45f, 0.05f, 0.45f), "ZD_Metal");
            }

            // a second, smaller desk to make the floor feel like an operations room
            Box("Side Desk", f, new Vector3(4.5f, 0.74f, -4.2f), new Vector3(2.4f, 0.08f, 0.9f), "ZD_Desk");
            Box("Side Desk Leg A", f, new Vector3(3.4f, 0.37f, -4.2f), new Vector3(0.08f, 0.74f, 0.8f), "ZD_Metal");
            Box("Side Desk Leg B", f, new Vector3(5.6f, 0.37f, -4.2f), new Vector3(0.08f, 0.74f, 0.8f), "ZD_Metal");
        }
    }
}
