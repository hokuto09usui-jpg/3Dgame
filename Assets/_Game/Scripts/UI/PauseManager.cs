
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PauseManager : MonoBehaviour
{
    [Header("パネル")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject tutorialPanel;

    private void Start()
    {
        pausePanel.SetActive(false);
        tutorialPanel.SetActive(false);
        menuPanel.SetActive(true);
    }

    private void Update()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null)
            return;

        if (SceneTransition.Instance != null &&
            SceneTransition.Instance.IsTransitioning)
            return;

        if (!EscapePressed())
            return;

        // プレイ中ならポーズ
        if (manager.State == GameState.Playing)
        {
            OpenPause();
        }
        // ポーズ中なら再開
        else if (manager.State == GameState.Paused)
        {
            if (tutorialPanel.activeSelf)
            {
                CloseTutorial();
            }
            else
            {
                Resume();
            }
        }
    }

    private bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame;

#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);

#else
        return false;
#endif
    }

    public void OpenPause()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null ||
            manager.State != GameState.Playing)
            return;

        manager.PauseGame();

        pausePanel.SetActive(true);
        menuPanel.SetActive(true);
        tutorialPanel.SetActive(false);
    }

    public void Resume()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null ||
            manager.State != GameState.Paused)
            return;

        pausePanel.SetActive(false);
        tutorialPanel.SetActive(false);

        manager.ResumeGame();
    }

    public void Retry()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null ||
            manager.State != GameState.Paused)
            return;

        manager.RetryGame();
    }

    public void ExitToStageSelect()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null ||
            manager.State != GameState.Paused)
            return;

        manager.BackToStageSelect();
    }

    public void OpenTutorial()
    {
        menuPanel.SetActive(false);
        tutorialPanel.SetActive(true);
    }

    public void CloseTutorial()
    {
        tutorialPanel.SetActive(false);
        menuPanel.SetActive(true);
    }
}
