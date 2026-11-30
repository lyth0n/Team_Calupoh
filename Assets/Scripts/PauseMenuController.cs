using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenuController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private GameObject gameOverPanel;

    [Header("Meta de Interacciones")]
    [Tooltip("GameObject que se mostrará cuando el contador de interacciones llegue a la meta.")]
    [SerializeField] private GameObject fiveInteractionsPanel;
    [SerializeField] private int targetInteractions = 5;

    [Header("Scenes")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Cursor Settings (Optional)")]
    [SerializeField] private bool manageCursorLock = false;

    public bool IsPaused { get; private set; }
    public bool IsGameOver { get; private set; }
    private bool targetReachedTriggered = false;

    private void Awake()
    {
        // Ensure gameplay starts unpaused and the menus start hidden
        IsPaused = false;
        IsGameOver = false;
        targetReachedTriggered = false;
        Time.timeScale = 1f;

        HideAllPanels();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        // Safety net if this object is destroyed or disabled while paused
        if (IsPaused || IsGameOver)
        {
            Time.timeScale = 1f;
        }
    }

    private void Update()
    {
        CheckInteractionGoal();

        if (!targetReachedTriggered && !IsGameOver && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
        }
    }

    private void CheckInteractionGoal()
    {
        if (targetReachedTriggered || IsGameOver) return;

        if (InteractableObject.TotalInteractions >= targetInteractions)
        {
            TriggerFiveInteractionsPause();
        }
    }

    public void TriggerFiveInteractionsPause()
    {
        targetReachedTriggered = true;
        IsPaused = true;
        Time.timeScale = 0f;

        PlayVictoryFanfareSound();
        ShowPanel(fiveInteractionsPanel);
        UnlockCursorIfManaged();
    }

    // Hook this up when the player loses, runs out of health/time, etc.
    public void TriggerGameOver()
    {
        if (IsGameOver) return;

        IsGameOver = true;
        IsPaused = true;
        Time.timeScale = 0f;

        ShowPanel(gameOverPanel);
        UnlockCursorIfManaged();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Guarantee normal time flow whenever a new scene loads
        Time.timeScale = 1f;
        IsPaused = false;
        IsGameOver = false;
        targetReachedTriggered = false;

        HideAllPanels();
    }

    // Hook this up to a UI Button ("Pause" or "Toggle Pause")
    public void TogglePause()
    {
        if (IsGameOver) return;

        if (IsPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    // Hook this up to a dedicated "Pause" UI Button if preferred
    public void PauseGame()
    {
        if (IsPaused || IsGameOver) return;

        IsPaused = true;
        Time.timeScale = 0f;

        ShowPanel(pauseMenuPanel);
        UnlockCursorIfManaged();
    }

    // Hook this up to your "Resume" UI Button
    public void ResumeGame()
    {
        if (!IsPaused || IsGameOver) return;

        IsPaused = false;
        Time.timeScale = 1f;

        HideAllPanels();

        if (manageCursorLock)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    // Hook this up to your "Main Menu" UI Button
    public void ReturnToMainMenu()
    {
        // Reset timeScale and pause state BEFORE loading the menu scene
        IsPaused = false;
        IsGameOver = false;
        Time.timeScale = 1f;
        InteractableObject.ResetInteractionCount();

        HideAllPanels();
        UnlockCursorIfManaged();

        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void ShowPanel(GameObject activePanel)
    {
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(pauseMenuPanel == activePanel);
        if (fiveInteractionsPanel != null) fiveInteractionsPanel.SetActive(fiveInteractionsPanel == activePanel);
        if (gameOverPanel != null) gameOverPanel.SetActive(gameOverPanel == activePanel);
    }

    private void HideAllPanels()
    {
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (fiveInteractionsPanel != null) fiveInteractionsPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }

    private void UnlockCursorIfManaged()
    {
        if (!manageCursorLock) return;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void PlayVictoryFanfareSound()
    {
        if (SFXManager.Instance == null) return;
        SFXManager.Instance.PlayFanfareSound();
    }
}