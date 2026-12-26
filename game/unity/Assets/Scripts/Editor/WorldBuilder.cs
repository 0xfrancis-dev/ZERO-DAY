using UnityEngine;
using ZeroDay.Game;

namespace ZeroDay.EditorTools
{
    /// <summary>
    /// Builds the areas around the SOC from primitives: corridor, atrium, server room and the night plaza outside.
    /// Called by SocSceneBuilder. Cheap on purpose (a handful of shadowless lights, no textures) for a 4 GB laptop.
    /// Layout (top view, +x east, +z north):  Plaza | Atrium | Corridor | SOC | Server room
    /// </summary>
    internal static class WorldBuilder
    {
        private const float H = 3.2f;

        /// <summary>A wall along the z axis at x = X with a 2.4 m automatic door in the middle. z0..z1 is the wall's extent.</summary>
        internal static void WallWithDoor(string name, Transform parent, float x, float z0, float z1, Material wall, Material dark)
        {
            const float gap = 1.2f;
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            SocSceneBuilder.Box("SegA", g, new Vector3(x, H * 0.5f, (z0 - gap) * 0.5f), new Vector3(0.2f, H, (-gap - z0)), wall);
            SocSceneBuilder.Box("SegB", g, new Vector3(x, H * 0.5f, (z1 + gap) * 0.5f), new Vector3(0.2f, H, (z1 - gap)), wall);
            SocSceneBuilder.Box("Lintel", g, new Vector3(x, 2.95f, 0f), new Vector3(0.2f, 0.5f, gap * 2f), wall);
            var doorRoot = new GameObject("Door").transform;
            doorRoot.SetParent(g, false);
            doorRoot.position = new Vector3(x, 0f, 0f);
            var panel = SocSceneBuilder.Box("Panel", doorRoot, new Vector3(x, 1.35f, 0f), new Vector3(0.12f, 2.7f, gap * 2f), dark);
            var door = doorRoot.gameObject.AddComponent<SlidingDoor>();
            door.panel = panel.transform;
        }

        private static void Room(string name, Transform parent, Vector3 center, Vector2 size, Material floor, Material wall, Material ceil, bool openWest, bool openEast)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            float cx = center.x, cz = center.z, w = size.x, d = size.y;
            SocSceneBuilder.Box("Floor", g, new Vector3(cx, -0.1f, cz), new Vector3(w, 0.2f, d), floor);
            SocSceneBuilder.Box("Ceiling", g, new Vector3(cx, H + 0.1f, cz), new Vector3(w, 0.2f, d), ceil);
            SocSceneBuilder.Box("Wall_N", g, new Vector3(cx, H * 0.5f, cz + d * 0.5f + 0.1f), new Vector3(w + 0.4f, H, 0.2f), wall);
            SocSceneBuilder.Box("Wall_S", g, new Vector3(cx, H * 0.5f, cz - d * 0.5f - 0.1f), new Vector3(w + 0.4f, H, 0.2f), wall);
            if (!openWest) SocSceneBuilder.Box("Wall_W", g, new Vector3(cx - w * 0.5f - 0.1f, H * 0.5f, cz), new Vector3(0.2f, H, d), wall);
            if (!openEast) SocSceneBuilder.Box("Wall_E", g, new Vector3(cx + w * 0.5f + 0.1f, H * 0.5f, cz), new Vector3(0.2f, H, d), wall);
        }

        private static void Lamp(string name, Transform parent, Vector3 pos, float range, float intensity, Color color)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.position = pos;
            l.type = LightType.Point; l.range = range; l.intensity = intensity; l.color = color; l.shadows = LightShadows.None;
        }

        internal static void BuildAll(Transform room, DialogueUI dlg, Material wall, Material floor, Material ceil, Material desk, Material dark, Material lightPanel, Material chair)
        {
            var root = new GameObject("World").transform;
            var cool = new Color(0.85f, 0.92f, 1f);
            var accent = SocSceneBuilder.Mat("Zd_Accent", new Color(0.05f, 0.3f, 0.35f), new Color(0.05f, 0.55f, 0.65f), 0.4f);
            var plantMat = SocSceneBuilder.Mat("Zd_Plant", new Color(0.08f, 0.30f, 0.14f), null, 0.2f);
            var sofaMat = SocSceneBuilder.Mat("Zd_Sofa", new Color(0.10f, 0.14f, 0.22f), null, 0.15f);

            // ---- corridor: x -15..-7, 3 m wide, joins the SOC's west door to the atrium ----
            Room("Corridor", root, new Vector3(-11f, 0f, 0f), new Vector2(8f, 3f), floor, wall, ceil, true, true);
            SocSceneBuilder.Box("CorridorStripe", root, new Vector3(-11f, 0.01f, 0f), new Vector3(7.6f, 0.02f, 0.12f), accent, false);
            Lamp("CorridorLight", root, new Vector3(-11f, 2.8f, 0f), 8f, 1.0f, cool);

            // ---- atrium: x -27..-15, z -8..8 ----
            Room("Atrium", root, new Vector3(-21f, 0f, 0f), new Vector2(12f, 16f), floor, wall, ceil, true, true);
            // the corridor mouth: the atrium's east wall needs an opening, so build it in two segments
            SocSceneBuilder.Box("AtriumEastA", root, new Vector3(-14.9f, H * 0.5f, -4.75f), new Vector3(0.2f, H, 6.5f), wall);
            SocSceneBuilder.Box("AtriumEastB", root, new Vector3(-14.9f, H * 0.5f, 4.75f), new Vector3(0.2f, H, 6.5f), wall);
            SocSceneBuilder.Box("AtriumEastTop", root, new Vector3(-14.9f, 2.95f, 0f), new Vector3(0.2f, 0.5f, 3f), wall);
            // the exit to the plaza: a door in the atrium's west wall
            WallWithDoor("AtriumExit", root, -27.1f, -8f, 8f, wall, dark);
            Lamp("AtriumLightA", root, new Vector3(-21f, 2.9f, -4f), 11f, 1.1f, cool);
            Lamp("AtriumLightB", root, new Vector3(-21f, 2.9f, 4f), 11f, 1.1f, cool);
            SocSceneBuilder.Box("NexusSign", root, new Vector3(-20.9f, 2.2f, 7.85f), new Vector3(5f, 0.7f, 0.06f), accent, false);
            // reception desk
            SocSceneBuilder.Box("ReceptionDesk", root, new Vector3(-21f, 0.55f, 4.5f), new Vector3(4.2f, 1.1f, 0.9f), desk);
            SocSceneBuilder.Box("ReceptionTop", root, new Vector3(-21f, 1.12f, 4.5f), new Vector3(4.4f, 0.06f, 1.1f), dark);
            // waiting area
            SocSceneBuilder.Box("SofaA", root, new Vector3(-24.5f, 0.3f, -3f), new Vector3(2.4f, 0.6f, 0.9f), sofaMat);
            SocSceneBuilder.Box("SofaB", root, new Vector3(-24.5f, 0.3f, -5.5f), new Vector3(2.4f, 0.6f, 0.9f), sofaMat);
            SocSceneBuilder.Box("CoffeeTable", root, new Vector3(-24.5f, 0.2f, -4.25f), new Vector3(1.2f, 0.4f, 0.8f), desk);
            foreach (var p in new[] { new Vector3(-26.2f, 0f, 7f), new Vector3(-16f, 0f, 7f), new Vector3(-26.2f, 0f, -7f), new Vector3(-16f, 0f, -7f) })
            {
                SocSceneBuilder.Box("PlantPot", root, new Vector3(p.x, 0.25f, p.z), new Vector3(0.5f, 0.5f, 0.5f), dark);
                var leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                leaf.name = "PlantLeaves"; leaf.transform.SetParent(root, false);
                leaf.transform.position = new Vector3(p.x, 1.0f, p.z); leaf.transform.localScale = new Vector3(0.9f, 1.1f, 0.9f);
                leaf.GetComponent<Renderer>().sharedMaterial = plantMat;
            }
            // Daniel Carter, Systems Administrator, at the reception end of the atrium
            SocSceneBuilder.BuildNpc(root, "daniel", new Vector3(-19f, 0f, 2.4f), 200f,
                SocSceneBuilder.Mat("Zd_ShirtDaniel", new Color(0.28f, 0.30f, 0.38f), null, 0.2f), SocSceneBuilder.Mat("Zd_SkinD", new Color(0.36f, 0.24f, 0.18f), null, 0.3f), dlg);

            // ---- the plaza outside: x -62..-27.4, z -26..26, a night-time NEXUS campus ----
            var outdoor = SocSceneBuilder.Mat("Zd_Ground", new Color(0.07f, 0.08f, 0.10f), null, 0.15f);
            var building = SocSceneBuilder.Mat("Zd_Building", new Color(0.09f, 0.11f, 0.16f), null, 0.1f);
            var windowMat = SocSceneBuilder.Mat("Zd_Window", new Color(0.05f, 0.08f, 0.12f), new Color(0.25f, 0.45f, 0.55f), 0.3f);
            SocSceneBuilder.Box("PlazaGround", root, new Vector3(-45f, -0.1f, 0f), new Vector3(36f, 0.2f, 54f), outdoor);
            SocSceneBuilder.Box("PlazaPath", root, new Vector3(-40f, 0.005f, 0f), new Vector3(26f, 0.02f, 3f), floor, false);
            // boundary: low walls so the player cannot leave the playable area
            // the west wall has an open gate (z -2..2) leading out to the city district
            SocSceneBuilder.Box("PlazaWallW_N", root, new Vector3(-63f, 1.5f, 14.5f), new Vector3(0.4f, 3f, 25f), building);
            SocSceneBuilder.Box("PlazaWallW_S", root, new Vector3(-63f, 1.5f, -14.5f), new Vector3(0.4f, 3f, 25f), building);
            SocSceneBuilder.Box("PlazaGateLintel", root, new Vector3(-63f, 3.4f, 0f), new Vector3(0.6f, 0.8f, 4.4f), accent, false);
            var city = new GameObject("CityDistrict").AddComponent<CityDistrict>();
            city.transform.SetParent(root, false);
            SocSceneBuilder.Box("PlazaWallN", root, new Vector3(-45f, 1.5f, 27f), new Vector3(36f, 3f, 0.4f), building);
            SocSceneBuilder.Box("PlazaWallS", root, new Vector3(-45f, 1.5f, -27f), new Vector3(36f, 3f, 0.4f), building);
            SocSceneBuilder.Box("PlazaWallE_N", root, new Vector3(-27.1f, 1.5f, 17.5f), new Vector3(0.4f, 3f, 19f), building);
            SocSceneBuilder.Box("PlazaWallE_S", root, new Vector3(-27.1f, 1.5f, -17.5f), new Vector3(0.4f, 3f, 19f), building);
            // neighbouring towers (fictional)
            float[] bz = { -18f, -6f, 8f, 20f };
            float[] bh = { 14f, 22f, 17f, 26f };
            for (int i = 0; i < bz.Length; i++)
            {
                SocSceneBuilder.Box("Tower" + i, root, new Vector3(-58f, bh[i] * 0.5f, bz[i]), new Vector3(8f, bh[i], 8f), building);
                SocSceneBuilder.Box("TowerWindows" + i, root, new Vector3(-53.9f, bh[i] * 0.5f, bz[i]), new Vector3(0.1f, bh[i] * 0.8f, 5f), windowMat, false);
            }
            // fountain and lamp posts
            SocSceneBuilder.Box("FountainBase", root, new Vector3(-45f, 0.3f, 8f), new Vector3(5f, 0.6f, 5f), building);
            SocSceneBuilder.Box("FountainCore", root, new Vector3(-45f, 1.2f, 8f), new Vector3(0.6f, 1.8f, 0.6f), accent);
            foreach (var z in new[] { -16f, -8f, 0f, 8f, 16f })
            {
                SocSceneBuilder.Box("LampPost", root, new Vector3(-33f, 2f, z + 3f), new Vector3(0.15f, 4f, 0.15f), dark);
                SocSceneBuilder.Box("LampHead", root, new Vector3(-33f, 4.05f, z + 3f), new Vector3(0.5f, 0.12f, 0.5f), lightPanel, false);
            }
            Lamp("PlazaLightA", root, new Vector3(-33f, 4.5f, -5f), 22f, 1.3f, new Color(0.8f, 0.9f, 1f));
            Lamp("PlazaLightB", root, new Vector3(-45f, 4.5f, 12f), 22f, 1.2f, new Color(0.5f, 0.8f, 1f));
            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional; moon.intensity = 0.35f; moon.color = new Color(0.55f, 0.65f, 0.9f); moon.shadows = LightShadows.None;
            moon.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // ---- server room: x 7..19, z -5..5, entered from the SOC's east door ----
            Room("ServerRoom", root, new Vector3(13f, 0f, 0f), new Vector2(12f, 10f), floor, wall, ceil, true, false);
            // close the west wall except for the doorway (the SOC's own east wall carries the door)
            SocSceneBuilder.Box("ServerWestA", root, new Vector3(6.9f, H * 0.5f, -3.1f), new Vector3(0.2f, H, 3.8f), wall);
            SocSceneBuilder.Box("ServerWestB", root, new Vector3(6.9f, H * 0.5f, 3.1f), new Vector3(0.2f, H, 3.8f), wall);
            Lamp("ServerLightA", root, new Vector3(11f, 2.8f, 0f), 9f, 0.7f, new Color(0.6f, 0.75f, 1f));
            Lamp("ServerLightB", root, new Vector3(16f, 2.8f, 0f), 9f, 0.6f, new Color(1f, 0.45f, 0.5f));
            var led = SocSceneBuilder.Mat("Zd_Led", new Color(0.02f, 0.2f, 0.05f), new Color(0.1f, 1.2f, 0.3f), 0.3f);
            foreach (float z in new[] { -3.6f, -1.8f, 0f, 1.8f })
                for (int k = 0; k < 2; k++)
                {
                    float x = 10.5f + k * 3.2f;
                    SocSceneBuilder.Box("Rack_" + k + "_" + z, root, new Vector3(x, 1.1f, z + 0.6f), new Vector3(0.9f, 2.2f, 0.9f), dark);
                    SocSceneBuilder.Box("RackLeds_" + k + "_" + z, root, new Vector3(x - 0.46f, 1.4f, z + 0.6f), new Vector3(0.03f, 0.9f, 0.5f), led, false);
                }
            // GHOST's terminal on the far wall
            var ghostMat = SocSceneBuilder.Mat("Zd_Ghost", new Color(0.15f, 0.02f, 0.04f), new Color(0.9f, 0.1f, 0.25f), 0.5f);
            var screen = SocSceneBuilder.Box("GhostScreen", root, new Vector3(18.85f, 1.7f, 0f), new Vector3(0.08f, 1.5f, 2.6f), ghostMat);
            screen.AddComponent<GhostScreen>();
            var gn = screen.AddComponent<NpcInteractable>();
            gn.npcId = "ghost"; gn.dialogueUI = dlg; gn.faceOnInteract = false;
            SocSceneBuilder.Box("GhostConsole", root, new Vector3(18.3f, 0.5f, 0f), new Vector3(0.9f, 1.0f, 2.8f), dark);

            // ---- area names ----
            var hud = new GameObject("HudOverlay").AddComponent<HudOverlay>();
            hud.zones = new[]
            {
                Zone("NEXUS Security Operations Center", new Vector3(0f, 0f, 0f), new Vector3(14f, 5f, 12f)),
                Zone("Server Room", new Vector3(13f, 0f, 0f), new Vector3(12f, 5f, 10f)),
                Zone("Corridor", new Vector3(-11f, 0f, 0f), new Vector3(8f, 5f, 3f)),
                Zone("NEXUS Atrium", new Vector3(-21f, 0f, 0f), new Vector3(12f, 5f, 16f)),
                Zone("NEXUS Plaza", new Vector3(-45f, 0f, 0f), new Vector3(36f, 5f, 54f)),
                Zone("Downtown District", new Vector3(-133f, 0f, 0f), new Vector3(140f, 5f, 156f)),
            };
        }

        private static HudOverlay.Zone Zone(string title, Vector3 center, Vector3 size)
        {
            return new HudOverlay.Zone { title = title, center = center, size = size };
        }
    }
}
