using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

/**This script manages opening and closing different scenes and panels*/
public class SceneManger : MonoBehaviour
{
    public GameObject pauseMenu;
    public GameObject tutorial;

    public bool lockCursorDuringGameplay = true;
    public static bool isPaused = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Resume();
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
            {
                //If viewing tutorial inside the pause menu, go back to main pause screen first
                if (tutorial != null && tutorial.activeSelf)
                {
                    tutorial.SetActive(false);
                    pauseMenu.SetActive(true);
                }
                else
                {
                    Resume();
                }
            }
            else
            {
                Pause();
            }
        }
    }

    public void Pause()
    {
        pauseMenu.SetActive(true);
        Time.timeScale = 0f; // Freezes physics, movement, and timers
        AudioListener.pause = true; // Pauses all scene audio
        isPaused = true;

        if (lockCursorDuringGameplay)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public void Resume()
    {
        pauseMenu.SetActive(false);
        if (tutorial != null) tutorial.SetActive(false);

        Time.timeScale = 1f;
        AudioListener.pause = false;
        isPaused = false;

        if (lockCursorDuringGameplay)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void LoadScene(string SceneName)
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        isPaused = false;
        SceneManager.LoadScene(SceneName);
    }

    public void QuitGame()
    {
        Debug.Log("Quitting game...");
        Application.Quit();
    }

    public void OpenTutorial()
    {
        if (tutorial == null) return;

        if (pauseMenu != null)
            pauseMenu.SetActive(false);

        tutorial.SetActive(true);
    }

    public void CloseTutorial()
    {
        if (tutorial != null)
            tutorial.SetActive(false);

        if (pauseMenu != null && isPaused)
            pauseMenu.SetActive(true);
    }
}
