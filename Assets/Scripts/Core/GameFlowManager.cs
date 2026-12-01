using UnityEngine;

namespace ZeroDay
{
    /// <summary>High-level navigation: menu to mission, mission to mission, back to menu.</summary>
    public class GameFlowManager : MonoBehaviour
    {
        public const string MenuScene = "MainMenu";
        public const string SocScene = "SOC";

        public static GameFlowManager Instance { get; private set; }
        public int PendingMissionId { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public bool StartMission(int missionId)
        {
            if (MissionManager.Instance.Database == null || !MissionManager.Instance.IsUnlocked(missionId)) return false;
            PendingMissionId = missionId;
            GameManager.Instance.SetState(GameState.Briefing);
            SceneTransitionManager.Instance.LoadScene(SocScene);
            return true;
        }

        public bool NewGame() { return StartMission(1); }

        public bool Continue()
        {
            int id = SaveManager.Instance.GetContinueMissionId(MissionManager.Instance.Database);
            return StartMission(id);
        }

        public void ReturnToMenu()
        {
            MissionManager.Instance.EndSession();
            PendingMissionId = 0;
            GameManager.Instance.SetState(GameState.MainMenu);
            SceneTransitionManager.Instance.LoadScene(MenuScene);
        }

        public void ClearPending() { PendingMissionId = 0; }
    }
}
