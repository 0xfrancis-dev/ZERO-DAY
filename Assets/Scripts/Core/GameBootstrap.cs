using UnityEngine;

namespace ZeroDay
{
    /// <summary>
    /// Creates the persistent systems object before the first scene loads, so every scene
    /// (and the Editor's Play button from any scene) has the managers with no Inspector wiring.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            if (GameManager.Instance != null) return;

            var go = new GameObject("[ZeroDay Systems]");
            Object.DontDestroyOnLoad(go);

            go.AddComponent<SecurityEventLogger>();
            go.AddComponent<SettingsManager>();
            go.AddComponent<SaveManager>();
            go.AddComponent<AudioManager>();
            go.AddComponent<EvidenceManager>();
            go.AddComponent<InvestigationManager>();
            go.AddComponent<ThreatAnalysisManager>();
            go.AddComponent<SecurityDecisionManager>();
            go.AddComponent<ScoreManager>();
            go.AddComponent<IncidentReportManager>();
            go.AddComponent<MissionManager>();
            go.AddComponent<SceneTransitionManager>();
            go.AddComponent<GameFlowManager>();
            var gm = go.AddComponent<GameManager>();
            gm.Initialize();
        }
    }
}
