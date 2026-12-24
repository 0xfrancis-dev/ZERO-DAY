using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using ZeroDay.Game;

namespace ZeroDay.EditorTools
{
    /// <summary>
    /// Menu: ZERO-DAY > Build SOC Scene. Creates a small, cheap-to-render NEXUS Security Operations Centre
    /// from primitives (no imported art), the player rig, interaction prompt, terminal UI and start menu,
    /// then saves it as Assets/Scenes/SocRoom.unity and adds it to the Build Settings.
    /// Designed for a low-memory machine: ~25 objects, 4 point lights without shadows, no textures.
    /// </summary>
    public static class SocSceneBuilder
    {
        internal const string ScenePath = "Assets/Scenes/SocRoom.unity";

        [MenuItem("ZERO-DAY/Build SOC Scene")]
        public static void Build()
        {
            if (!EditorUtility.DisplayDialog("Build SOC scene",
                "This creates a new scene at " + ScenePath + " (an existing one is replaced). Continue?", "Build", "Cancel"))
                return;
            BuildBatch();
        }

        /// <summary>Same as the menu command but with no dialog, so it can run from a command line build.</summary>
        public static void BuildBatch()
        {
            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Materials");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.14f, 0.17f, 0.24f);

            var floorMat = Mat("Zd_Floor", new Color(0.10f, 0.12f, 0.16f), null, 0.35f);
            var wallMat = Mat("Zd_Wall", new Color(0.16f, 0.19f, 0.25f), null, 0.1f);
            var ceilMat = Mat("Zd_Ceiling", new Color(0.12f, 0.14f, 0.18f), null, 0.05f);
            var deskMat = Mat("Zd_Desk", new Color(0.22f, 0.24f, 0.29f), null, 0.3f);
            var darkMat = Mat("Zd_Dark", new Color(0.04f, 0.05f, 0.07f), null, 0.4f);
            var screenMat = Mat("Zd_Screen", new Color(0.02f, 0.10f, 0.14f), new Color(0.05f, 0.55f, 0.65f), 0.5f);
            var dimScreenMat = Mat("Zd_ScreenDim", new Color(0.02f, 0.06f, 0.09f), new Color(0.02f, 0.18f, 0.24f), 0.5f);
            var lightMat = Mat("Zd_LightPanel", new Color(0.8f, 0.9f, 1f), new Color(1.2f, 1.3f, 1.4f), 0.2f);
            var chairMat = Mat("Zd_Chair", new Color(0.08f, 0.10f, 0.14f), null, 0.2f);

            var room = new GameObject("Room").transform;
            Box("Floor", room, new Vector3(0, -0.1f, 0), new Vector3(14, 0.2f, 12), floorMat);
            Box("Ceiling", room, new Vector3(0, 3.3f, 0), new Vector3(14, 0.2f, 12), ceilMat);
            Box("Wall_Back", room, new Vector3(0, 1.6f, 6.1f), new Vector3(14.4f, 3.2f, 0.2f), wallMat);
            Box("Wall_Front", room, new Vector3(0, 1.6f, -6.1f), new Vector3(14.4f, 3.2f, 0.2f), wallMat);
            WorldBuilder.WallWithDoor("Wall_Left", room, -7.1f, -6.2f, 6.2f, wallMat, darkMat);
            WorldBuilder.WallWithDoor("Wall_Right", room, 7.1f, -6.2f, 6.2f, wallMat, darkMat);
            Box("WallDisplay", room, new Vector3(0, 1.9f, 5.95f), new Vector3(6f, 2.2f, 0.05f), screenMat);

            // ceiling lights: 4 shadowless point lights
            int li = 0;
            foreach (float x in new[] { -3.5f, 3.5f })
                foreach (float z in new[] { -2.5f, 2.5f })
                {
                    Box("LightPanel" + (++li), room, new Vector3(x, 3.18f, z), new Vector3(1.6f, 0.04f, 0.6f), lightMat, false);
                    var l = new GameObject("PointLight" + li).AddComponent<Light>();
                    l.transform.SetParent(room, false);
                    l.transform.position = new Vector3(x, 2.8f, z);
                    l.type = LightType.Point; l.range = 9f; l.intensity = 1.1f;
                    l.color = new Color(0.85f, 0.92f, 1f); l.shadows = LightShadows.None;
                }

            // decorative desks with dim monitors
            foreach (var p in new[] { new Vector2(-4f, -1.2f), new Vector2(4f, -1.2f), new Vector2(-4f, 2.4f), new Vector2(0f, 2.4f), new Vector2(4f, 2.4f) })
                BuildDesk(room, "Desk_" + p.x + "_" + p.y, p.x, p.y, deskMat, darkMat, dimScreenMat, chairMat);

            // the player's workstation
            var ws = new GameObject("Workstation").transform;
            ws.SetParent(room, false);
            BuildDesk(ws, "PlayerDesk", 0f, -1.2f, deskMat, darkMat, screenMat, chairMat);
            var seat = new GameObject("SeatPoint").transform;
            seat.SetParent(ws, false);
            seat.position = new Vector3(0f, 1.22f, -2.15f);
            seat.rotation = Quaternion.Euler(6f, 0f, 0f);

            // player rig
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.05f, -4.6f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.3f; cc.slopeLimit = 45f;
            var camRoot = new GameObject("CameraRoot").transform;
            camRoot.SetParent(player.transform, false);
            camRoot.localPosition = new Vector3(0, 1.65f, 0);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(camRoot, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.02f, 0.03f, 0.06f);
            camGo.AddComponent<AudioListener>();
            var fpc = player.AddComponent<FirstPersonController>();
            fpc.cameraRoot = camRoot;

            // HUD: crosshair + interaction prompt
            var hud = MakeCanvas("HudCanvas", 5);
            var dot = new GameObject("Crosshair", typeof(RectTransform)).AddComponent<Image>();
            dot.transform.SetParent(hud.transform, false);
            dot.color = new Color(1f, 1f, 1f, 0.55f);
            dot.rectTransform.sizeDelta = new Vector2(6, 6);
            var promptText = MakeText("InteractionPrompt", hud.transform, TextAnchor.MiddleCenter, 28, new Color(0.9f, 0.95f, 1f));
            promptText.rectTransform.anchoredPosition = new Vector2(0, -130);
            promptText.rectTransform.sizeDelta = new Vector2(900, 60);
            var prompt = promptText.gameObject.AddComponent<InteractionPrompt>();
            prompt.label = promptText;
            fpc.prompt = prompt;

            // terminal overlay
            var tc = MakeCanvas("TerminalCanvas", 10);
            var termUi = tc.gameObject.AddComponent<TerminalUI>();
            var frame = MakePanel("Frame", tc.transform, new Color(0.13f, 0.83f, 0.93f, 0.55f));
            Stretch(frame, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero);
            var body = MakePanel("Panel", frame.transform, new Color(0.04f, 0.07f, 0.12f, 0.98f));
            Stretch(body, Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3));

            var outArea = MakePanel("OutputArea", body.transform, new Color(0, 0, 0, 0));
            outArea.gameObject.AddComponent<RectMask2D>();
            Stretch(outArea, new Vector2(0f, 0f), new Vector2(0.72f, 1f), new Vector2(16, 14), new Vector2(-8, -14));
            var outText = MakeText("Output", outArea.transform, TextAnchor.LowerLeft, 18, new Color(0.79f, 0.82f, 0.85f));
            outText.horizontalOverflow = HorizontalWrapMode.Wrap; outText.verticalOverflow = VerticalWrapMode.Overflow;
            outText.supportRichText = true;
            Stretch(outText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var sideArea = MakePanel("ObjectivesArea", body.transform, new Color(0.06f, 0.10f, 0.18f, 1f));
            Stretch(sideArea, new Vector2(0.73f, 0f), new Vector2(1f, 1f), new Vector2(8, 8), new Vector2(-8, -8));
            var sideText = MakeText("Objectives", sideArea.transform, TextAnchor.UpperLeft, 15, new Color(0.79f, 0.82f, 0.85f));
            sideText.horizontalOverflow = HorizontalWrapMode.Wrap; sideText.verticalOverflow = VerticalWrapMode.Truncate;
            sideText.supportRichText = true;
            Stretch(sideText.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 10), new Vector2(-10, -10));

            termUi.panel = frame.gameObject; termUi.outputText = outText; termUi.objectivesText = sideText;

            // dialogue box
            var dc = MakeCanvas("DialogueCanvas", 12);
            var dlg = dc.gameObject.AddComponent<DialogueUI>();
            var dFrame = MakePanel("Frame", dc.transform, new Color(0.98f, 0.75f, 0.14f, 0.55f));
            Stretch(dFrame, new Vector2(0.10f, 0.04f), new Vector2(0.90f, 0.38f), Vector2.zero, Vector2.zero);
            var dBody = MakePanel("Panel", dFrame.transform, new Color(0.04f, 0.07f, 0.12f, 0.97f));
            Stretch(dBody, Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3));
            var dText = MakeText("Dialogue", dBody.transform, TextAnchor.UpperLeft, 24, new Color(0.9f, 0.92f, 0.95f));
            dText.horizontalOverflow = HorizontalWrapMode.Wrap; dText.verticalOverflow = VerticalWrapMode.Truncate; dText.supportRichText = true;
            Stretch(dText.rectTransform, Vector2.zero, Vector2.one, new Vector2(22, 16), new Vector2(-22, -16));
            dlg.panel = dFrame.gameObject; dlg.bodyText = dText;

            // colleagues
            BuildNpc(room, "maya", new Vector3(-2.3f, 0f, -3.3f), 25f, Mat("Zd_ShirtMaya", new Color(0.05f, 0.45f, 0.5f), null, 0.2f), Mat("Zd_SkinA", new Color(0.45f, 0.30f, 0.22f), null, 0.3f), dlg);
            BuildNpc(room, "elias", new Vector3(2.3f, 0f, -3.3f), -25f, Mat("Zd_ShirtElias", new Color(0.55f, 0.38f, 0.08f), null, 0.2f), Mat("Zd_SkinB", new Color(0.70f, 0.52f, 0.40f), null, 0.3f), dlg);

            BuildNpc(room, "shaw", new Vector3(5.2f, 0f, 4.2f), 215f, Mat("Zd_ShirtShaw", new Color(0.10f, 0.10f, 0.14f), null, 0.2f), Mat("Zd_SkinC", new Color(0.55f, 0.38f, 0.28f), null, 0.3f), dlg);

            WorldBuilder.BuildAll(room, dlg, wallMat, floorMat, ceilMat, deskMat, darkMat, lightMat, chairMat);

            var wst = ws.gameObject.AddComponent<WorkstationTerminal>();
            wst.seatPoint = seat; wst.terminalUI = termUi;

            // session + menu
            new GameObject("GameSession").AddComponent<GameSession>();
            var menu = new GameObject("StartMenu").AddComponent<StartMenu>();
            menu.player = fpc; menu.terminalUI = termUi; menu.dialogueUI = dlg;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("ZERO//DAY: SOC scene built at " + ScenePath + ". Press Play.");
        }

        internal static void BuildNpc(Transform parent, string id, Vector3 pos, float yaw, Material shirt, Material skin, DialogueUI ui)
        {
            var root = new GameObject("NPC_" + id);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            Part(PrimitiveType.Capsule, "Body", root.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.55f, 0.5f, 0.55f), shirt);
            Part(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 1.62f, 0f), new Vector3(0.3f, 0.3f, 0.3f), skin);
            Part(PrimitiveType.Cube, "Legs", root.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.34f, 0.44f, 0.22f), Mat("Zd_Dark", new Color(0.04f, 0.05f, 0.07f), null, 0.4f));

            var col = root.AddComponent<CapsuleCollider>();
            col.height = 1.8f; col.radius = 0.32f; col.center = new Vector3(0f, 0.9f, 0f);
            var npc = root.AddComponent<NpcInteractable>();
            npc.npcId = id; npc.dialogueUI = ui;
            root.AddComponent<NpcAnimator>();
        }

        internal static void Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());   // the root carries one capsule collider
        }

        private static void BuildDesk(Transform parent, string name, float x, float z, Material desk, Material dark, Material screen, Material chair)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            Box("Top", g, new Vector3(x, 0.74f, z), new Vector3(2.0f, 0.06f, 0.9f), desk);
            Box("LegL", g, new Vector3(x - 0.9f, 0.37f, z), new Vector3(0.06f, 0.74f, 0.8f), dark);
            Box("LegR", g, new Vector3(x + 0.9f, 0.37f, z), new Vector3(0.06f, 0.74f, 0.8f), dark);
            Box("MonitorStand", g, new Vector3(x, 0.88f, z + 0.25f), new Vector3(0.08f, 0.26f, 0.08f), dark);
            Box("Monitor", g, new Vector3(x, 1.18f, z + 0.25f), new Vector3(0.95f, 0.52f, 0.04f), screen);
            Box("Keyboard", g, new Vector3(x, 0.775f, z - 0.15f), new Vector3(0.46f, 0.025f, 0.15f), dark);
            Box("ChairSeat", g, new Vector3(x, 0.46f, z - 0.95f), new Vector3(0.5f, 0.08f, 0.5f), chair);
            Box("ChairBack", g, new Vector3(x, 0.78f, z - 1.2f), new Vector3(0.5f, 0.6f, 0.07f), chair);
            Box("ChairStem", g, new Vector3(x, 0.23f, z - 0.95f), new Vector3(0.07f, 0.46f, 0.07f), dark);
        }

        internal static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        internal static Material Mat(string name, Color color, Color? emission, float smoothness)
        {
            string path = "Assets/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader sh = GraphicsSettings.currentRenderPipeline != null ? Shader.Find("Universal Render Pipeline/Lit") : null;
                if (sh == null) sh = Shader.Find("Standard");
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            m.color = color;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        internal static Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        private static Text MakeText(string name, Transform parent, TextAnchor anchor, int size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.alignment = anchor; t.fontSize = size; t.color = color; t.raycastTarget = false;
            return t;
        }

        private static Image MakePanel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color; img.raycastTarget = false;
            return img;
        }

        private static void Stretch(Graphic g, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax) { Stretch(g.rectTransform, min, max, offMin, offMax); }

        private static void Stretch(RectTransform rt, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        {
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = offMin; rt.offsetMax = offMax;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
