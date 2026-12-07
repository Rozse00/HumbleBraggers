
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public enum GameState
    {
        Playing,
        Won,
        Lost,
        Paused
    }

    [Header("References")]
    [SerializeField] private Orb orb;
    [SerializeField] private PlayerHealth wallpaperManHealth;
    [SerializeField] private PlayerController playerController;

    [Header("Game Settings")]
    public float survivalTime = 300f; // 5 minutes
    public bool requireWallpaperManDefeated = false;

    [Header("UI Panels")]
    public GameObject winPanel;
    public GameObject losePanel;
    public GameObject pausePanel;

    [Header("UI Text")]
    public TMP_Text timerText;

    [Header("Scene Settings")]
    public string mainMenuSceneName = "MainMenu";

    [Header("Player Health")]
    [SerializeField] private PlayerHealth playerHealth;


    // Current game information
    public GameState currentState = GameState.Playing;

    private float elapsedTime = 0f;
    private float orbCharge = 1f;

    private bool wallpaperManDefeated = false;
    private bool wallpaperManEntered = false;

    public float TimeRemaining
    {
        get { return Mathf.Max(0f, survivalTime - elapsedTime); }
    }

    private void Start()
    {
        Time.timeScale = 1f;

        currentState = GameState.Playing;
        elapsedTime = 0f;
        orbCharge = 1f;

        if (winPanel != null)
            winPanel.SetActive(false);

        if (losePanel != null)
            losePanel.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(false);

        UpdateTimerUI();
    }

    private void Update()
    {
        if (currentState != GameState.Playing) return;

        // Check if player has died
        if (playerHealth != null && playerHealth.IsDead)
        {
            PlayerDied();
            return;
        }

        elapsedTime += Time.deltaTime;
        UpdateTimerUI();

        if (elapsedTime >= survivalTime)
        {
            if (!requireWallpaperManDefeated || wallpaperManDefeated)
                WinGame();
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText == null)
            return;

        int minutes = Mathf.FloorToInt(TimeRemaining / 60f);
        int seconds = Mathf.FloorToInt(TimeRemaining % 60f);

        timerText.text = string.Format(
            "{0:00}:{1:00}",
            minutes,
            seconds
        );
    }

    private void OnEnable()
    {
        if (orb != null) orb.OnEnergyChange += HandleOrbChanged;
        if (wallpaperManHealth != null) wallpaperManHealth.OnDied += NotifyWallpaperManDefeated;
    }

    private void OnDisable()
    {
        if (orb != null) orb.OnEnergyChange -= HandleOrbChanged;
        if (wallpaperManHealth != null) wallpaperManHealth.OnDied -= NotifyWallpaperManDefeated;
    }

    // ORB SYSTEM

    public void SetOrbCharge(float charge)
    {
        orbCharge = Mathf.Clamp01(charge);

        if (currentState != GameState.Playing)
            return;

        if (orbCharge <= 0f)
        {
            LoseGame();
        }
    }

    private void HandleOrbChanged(float energy, float delta)
    {
        SetOrbCharge(orb.MaxEnergy > 0f ? energy / orb.MaxEnergy : 0f);
    }

    // WALLPAPER MAN SYSTEM

    public void NotifyWallpaperManEntered()
    {
        wallpaperManEntered = true;

        if (currentState == GameState.Playing)
        {
            LoseGame();
        }
    }

    public void NotifyWallpaperManDefeated()
    {
        wallpaperManDefeated = true;
        WinGame();

    }

    // PLAYER SYSTEM

    public void PlayerDied()
    {
        if (currentState == GameState.Playing)
        {
            LoseGame();
        }
    }

    // GAME ENDING

    public void WinGame()
    {
        if (currentState != GameState.Playing)
            return;

        currentState = GameState.Won;

        Time.timeScale = 0f;

        if (winPanel != null)
            winPanel.SetActive(true);

        if (losePanel != null)
            losePanel.SetActive(false);

        ShowCursor();
    }

    public void LoseGame()
    {
        if (currentState != GameState.Playing)
            return;

        currentState = GameState.Lost;

        Time.timeScale = 0f;

        if (losePanel != null)
            losePanel.SetActive(true);

        if (winPanel != null)
            winPanel.SetActive(false);

        ShowCursor();
    }

    // PAUSE SYSTEM

    public void PauseGame()
    {
        if (currentState != GameState.Playing)
            return;

        currentState = GameState.Paused;

        Time.timeScale = 0f;

        if (pausePanel != null)
            pausePanel.SetActive(true);

        ShowCursor();
    }

    public void ResumeGame()
    {
        if (currentState != GameState.Paused)
            return;

        currentState = GameState.Playing;

        Time.timeScale = 1f;

        if (pausePanel != null)
            pausePanel.SetActive(false);

        HideCursor();
    }

    // SCENE MANAGEMENT

    public void RestartGame()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    public void MainMenu()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(mainMenuSceneName);
    }

    // CURSOR MANAGEMENT

    private void ShowCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void HideCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    

}
