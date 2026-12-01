using UnityEngine;

namespace ZeroDay
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public GameState State { get; private set; }
        public bool IsInitialized { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Explicit, ordered start-up (called by GameBootstrap after every manager exists).</summary>
        public void Initialize()
        {
            if (IsInitialized) return;

            SettingsManager.Instance.Load();
            SaveManager.Instance.Load();
            AudioManager.Instance.Initialize();

            var db = Resources.Load<MissionDatabase>("MissionDatabase");
            if (db == null)
            {
                Debug.LogError("[ZERO//DAY] MissionDatabase not found in Resources. Run the menu item 'ZERO-DAY > Generate Mission Data'.");
            }
            else
            {
                foreach (string problem in db.Validate()) Debug.LogWarning("[ZERO//DAY] Mission data: " + problem);
            }

            MissionManager.Instance.Initialize(db);
            IsInitialized = true;
        }

        public void SetState(GameState state)
        {
            if (state == State) return;
            State = state;
            GameEvents.RaiseGameStateChanged(state);
        }

        public void QuitGame()
        {
            SaveManager.Instance.Save();
            SettingsManager.Instance.Commit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
