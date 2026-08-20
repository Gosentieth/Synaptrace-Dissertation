using System.Collections;
using Synaptrace.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Synaptrace.Core
{
    [DefaultExecutionOrder(-900)]
    public sealed class GameFlowController : MonoBehaviour
    {
        public const int CampaignLevelCount = 2;

        public enum FlowState
        {
            Title,
            Playing,
            Paused,
            PlayerDown,
            LevelComplete,
            CampaignComplete
        }

        public static GameFlowController Instance { get; private set; }

        [SerializeField] private float levelTransitionDelay = 1.6f;

        private Coroutine transitionRoutine;
        private bool campaignStarted;
        private int completedLevelCount;
        private float campaignElapsedTime;
        private float finalCampaignTime;
        private float lastLevelCompletionTime;
        private string currentLevelId = string.Empty;
        private string failureSource = string.Empty;

        public FlowState State { get; private set; }
        public int CurrentLevelNumber => Mathf.Clamp(SceneManager.GetActiveScene().buildIndex + 1, 1, TotalLevelCount);
        public int TotalLevelCount => CampaignLevelCount;
        public int CompletedLevelCount => completedLevelCount;
        public float CampaignElapsedTime => State == FlowState.CampaignComplete ? finalCampaignTime : campaignElapsedTime;
        public float LastLevelCompletionTime => lastLevelCompletionTime;
        public string CurrentLevelId => currentLevelId;
        public string FailureSource => failureSource;
        public bool IsGameplayActive => State == FlowState.Playing;
        public bool HasNextLevel => SceneManager.GetActiveScene().buildIndex + 1 < CampaignLevelCount;

        public string CurrentLevelName
        {
            get
            {
                switch (SceneManager.GetActiveScene().buildIndex)
                {
                    case 0:
                        return "Simulation Approach";
                    case 1:
                        return "Ruined Transit Hub";
                    default:
                        return SceneManager.GetActiveScene().name;
                }
            }
        }

        public string CurrentObjective
        {
            get
            {
                return SceneManager.GetActiveScene().buildIndex == 0
                    ? "Reach the elevated data gate."
                    : "Cross the hub and secure the Wreckage Basin exit.";
            }
        }

        public static GameFlowController EnsureExists()
        {
            if (Instance != null)
            {
                return Instance;
            }

            GameFlowController existing = FindFirstObjectByType<GameFlowController>();

            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject flowObject = new GameObject("Synaptrace Game Flow");
            return flowObject.AddComponent<GameFlowController>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += HandleSceneLoaded;
            ConfigureForScene(SceneManager.GetActiveScene());
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }

            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Instance = null;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (State == FlowState.Playing)
            {
                campaignElapsedTime += Time.unscaledDeltaTime;
            }

            bool cancelPressed = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1);

            if (cancelPressed)
            {
                if (State == FlowState.Playing)
                {
                    PauseGame();
                }
                else if (State == FlowState.Paused)
                {
                    ResumeGame();
                }
            }

            if (State == FlowState.Title
                && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            {
                StartCampaign();
            }
        }

        public void StartCampaign()
        {
            StopTransition();
            campaignStarted = true;
            completedLevelCount = 0;
            campaignElapsedTime = 0f;
            finalCampaignTime = 0f;
            lastLevelCompletionTime = 0f;
            failureSource = string.Empty;
            Time.timeScale = 1f;

            if (SceneManager.GetActiveScene().buildIndex != 0)
            {
                SceneManager.LoadScene(0, LoadSceneMode.Single);
                return;
            }

            State = FlowState.Playing;

            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.StartLevel();
            }

            ApplyControlsToCurrentPlayer();
        }

        public void NotifyLevelStarted(string levelId)
        {
            currentLevelId = levelId ?? string.Empty;
            failureSource = string.Empty;

            if (campaignStarted && State != FlowState.Paused)
            {
                State = FlowState.Playing;
                Time.timeScale = 1f;
            }

            ApplyControlsToCurrentPlayer();
        }

        public void NotifyPlayerDown(string sourceName)
        {
            if (State != FlowState.Playing)
            {
                return;
            }

            failureSource = string.IsNullOrWhiteSpace(sourceName) ? "signal corruption" : sourceName;
            State = FlowState.PlayerDown;
            ApplyControlsToCurrentPlayer();
        }

        public void NotifyLevelRestarted()
        {
            if (!campaignStarted)
            {
                return;
            }

            failureSource = string.Empty;
            State = FlowState.Playing;
            Time.timeScale = 1f;
            ApplyControlsToCurrentPlayer();
        }

        public void NotifyLevelCompleted(float completionTime)
        {
            if (State == FlowState.LevelComplete || State == FlowState.CampaignComplete)
            {
                return;
            }

            lastLevelCompletionTime = Mathf.Max(0f, completionTime);
            completedLevelCount = Mathf.Max(completedLevelCount, CurrentLevelNumber);
            failureSource = string.Empty;
            Time.timeScale = 0f;
            ApplyControlsToCurrentPlayer();

            if (HasNextLevel)
            {
                State = FlowState.LevelComplete;
                transitionRoutine = StartCoroutine(LoadNextLevelAfterDelay());
                return;
            }

            finalCampaignTime = campaignElapsedTime;
            State = FlowState.CampaignComplete;
        }

        public void PauseGame()
        {
            if (State != FlowState.Playing)
            {
                return;
            }

            State = FlowState.Paused;
            Time.timeScale = 0f;
            ApplyControlsToCurrentPlayer();
        }

        public void ResumeGame()
        {
            if (State != FlowState.Paused)
            {
                return;
            }

            State = FlowState.Playing;
            Time.timeScale = 1f;
            ApplyControlsToCurrentPlayer();
        }

        public void RestartCurrentLevel()
        {
            StopTransition();
            campaignStarted = true;
            failureSource = string.Empty;
            State = FlowState.Playing;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex, LoadSceneMode.Single);
        }

        public void ReturnToTitle()
        {
            StopTransition();
            campaignStarted = false;
            completedLevelCount = 0;
            campaignElapsedTime = 0f;
            finalCampaignTime = 0f;
            lastLevelCompletionTime = 0f;
            currentLevelId = string.Empty;
            failureSource = string.Empty;
            State = FlowState.Title;
            Time.timeScale = 1f;

            if (SceneManager.GetActiveScene().buildIndex == 0)
            {
                ConfigureForScene(SceneManager.GetActiveScene());
            }
            else
            {
                SceneManager.LoadScene(0, LoadSceneMode.Single);
            }
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ApplyControlsToCurrentPlayer()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();

            if (player != null)
            {
                player.SetControlsEnabled(State == FlowState.Playing);
            }
        }

#if UNITY_EDITOR
        public void SetTransitionDelayForTests(float delay)
        {
            levelTransitionDelay = Mathf.Max(0f, delay);
        }
#endif

        private IEnumerator LoadNextLevelAfterDelay()
        {
            yield return new WaitForSecondsRealtime(levelTransitionDelay);

            int nextBuildIndex = SceneManager.GetActiveScene().buildIndex + 1;
            Time.timeScale = 1f;
            SceneManager.LoadScene(nextBuildIndex, LoadSceneMode.Single);
            transitionRoutine = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ConfigureForScene(scene);
            StartCoroutine(ApplySceneStateAfterStart());
        }

        private void ConfigureForScene(Scene scene)
        {
            failureSource = string.Empty;

            if (!campaignStarted && scene.buildIndex == 0)
            {
                State = FlowState.Title;
                Time.timeScale = 0f;
            }
            else
            {
                campaignStarted = true;
                State = FlowState.Playing;
                Time.timeScale = 1f;
            }

            ApplyControlsToCurrentPlayer();
        }

        private IEnumerator ApplySceneStateAfterStart()
        {
            yield return null;
            ApplyControlsToCurrentPlayer();
        }

        private void StopTransition()
        {
            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
                transitionRoutine = null;
            }
        }
    }
}
