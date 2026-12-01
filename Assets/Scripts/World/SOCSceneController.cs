using UnityEngine;
using UnityEngine.UI;

namespace ZeroDay
{
    /// <summary>Entry point of the SOC scene: builds the room, the player and the UI, then starts the requested mission.</summary>
    public class SOCSceneController : MonoBehaviour
    {
        SOCEnvironment env;
        PlayerController player;
        PlayerInteraction interaction;
        SOCUIManager ui;
        bool subscribed;

        void Start()
        {
            Time.timeScale = 1f;
            UIFactory.EnsureEventSystem();

            GameManager gm = GameManager.Instance;
            MissionManager mm = gm != null ? MissionManager.Instance : null;
            if (mm == null || mm.Database == null)
            {
                ShowFatal("MISSION DATA NOT FOUND\n\nRun the menu item  ZERO-DAY > Setup Project,\nthen press Play from the MainMenu scene.");
                return;
            }

            env = SOCEnvironmentBuilder.Build(transform);
            BuildPlayer(env.playerStart);

            ui = new GameObject("SOC UI Manager").AddComponent<SOCUIManager>();
            ui.Initialize(player, interaction);

            env.terminal.onInteract.AddListener(ui.OpenTerminal);
            for (int i = 0; i < env.racks.Count; i++)
            {
                int number = i + 1;
                env.racks[i].onInteract.AddListener(() => RackToast(number));
            }

            int pending = GameFlowManager.Instance.PendingMissionId;
            if (pending > 0 || mm.CurrentMission == null)
            {
                int id = pending > 0 ? pending : 1;
                if (!mm.StartMission(id))
                {
                    ShowFatal("MISSION " + id + " COULD NOT BE STARTED\n\n(Is it unlocked, and has mission data been generated?)");
                    return;
                }
                GameFlowManager.Instance.ClearPending();
            }

            GameEvents.DashboardChanged += OnDashboard;
            subscribed = true;
            OnDashboard(mm.Dashboard);

            AudioManager.Instance.PlayMusic(SoundId.SocAmbience);
            gm.SetState(GameState.SOC);
            ui.ShowBriefing();
        }

        void OnDestroy()
        {
            if (subscribed) GameEvents.DashboardChanged -= OnDashboard;
        }

        void Update()
        {
            if (ui != null && Input.GetKeyDown(KeyCode.Escape)) ui.HandleEscape();
        }

        void OnDashboard(DashboardState d)
        {
            if (env != null) env.SetStatusColor(UiPalette.For(d.SystemStatus));
        }

        void RackToast(int number)
        {
            DashboardState d = MissionManager.Instance.Dashboard;
            string status = d.SystemStatus == SystemStatus.Online ? "ALL NODES NOMINAL. NO FAULTS REPORTED."
                          : d.SystemStatus == SystemStatus.Degraded ? "DEGRADED. SOME NODES REPORTING ERRORS."
                          : "COMPROMISED. INTEGRITY ALERTS ON MULTIPLE NODES.";
            ui.Toast("SERVER RACK 0" + number + ":  " + status);
        }

        void BuildPlayer(Vector3 position)
        {
            var go = new GameObject("Player");
            go.transform.position = position;
            go.transform.rotation = Quaternion.identity;   // facing +Z, toward the workstation

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.03f;

            player = go.AddComponent<PlayerController>();

            Transform pivot = new GameObject("Camera Pivot").transform;
            pivot.SetParent(go.transform, false);
            pivot.localPosition = new Vector3(0f, 1.62f, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pivot, false);
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UiPalette.Black;
            camGo.AddComponent<AudioListener>();

            player.Setup(pivot);
            interaction = go.AddComponent<PlayerInteraction>();
            interaction.Setup(cam, player);
        }

        void ShowFatal(string message)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            var camGo = new GameObject("Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UiPalette.Navy;
            camGo.AddComponent<AudioListener>();

            Canvas canvas = UIFactory.CreateCanvas("Error", 10, transform);
            Text t = UIFactory.Label(canvas.transform, message, 40, UiPalette.Red, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Stretch(t.rectTransform, 100f, 100f, 100f, 200f);
            Button b = UIFactory.MakeButton(canvas.transform, "RETURN TO MAIN MENU", () => GameFlowManager.Instance.ReturnToMenu(), 28);
            UIFactory.Anchor((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(600f, 70f));
            UIFactory.EnsureEventSystem();
        }
    }
}
