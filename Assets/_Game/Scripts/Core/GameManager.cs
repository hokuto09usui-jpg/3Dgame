
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance
    {
        get;
        private set;
    }

    [Header("ステージ設定")]
    [SerializeField] private StageData defaultStage;

    [Header("ゲーム開始演出")]
    [SerializeField] private float tutorialDuration = 5f;
    [SerializeField] private float readyDuration = 1.5f;
    [SerializeField] private float goDuration = 0.5f;
    [SerializeField] private float finishDuration = 1.5f;

    [Header("プレイヤー初期設定")]
    [SerializeField] private int maxHP = 100;
    [SerializeField] private float maxGuard = 100f;

    [Header("UI")]
    [SerializeField] private GameHUD hud;
    [SerializeField] private ResultUI resultUI;

    [Header("死亡演出")]
    [SerializeField]
    private float playerDeathDuration = 1.5f;

    public GameState State { get; private set; }

    public StageData CurrentStage { get; private set; }

    public int Score { get; private set; }
    public int CurrentHP { get; private set; }
    public float CurrentGuard { get; private set; }
    public float RemainingTime { get; private set; }
    public float ElapsedTime { get; private set; }

    public int MaxHP => maxHP;
    public float MaxGuard => maxGuard;

    public bool IsPlaying =>
        State == GameState.Playing;

    public bool IsCleared { get; private set; }

    private bool isLeavingScene;

    public event Action<GameState> OnStateChanged;
    public event Action OnStatusChanged;

    private float defaultFixedDeltaTime;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        defaultFixedDeltaTime = Time.fixedDeltaTime;
    }

    private void Start()
    {
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        CurrentStage = GameSession.SelectedStage;

        if (CurrentStage == null)
        {
            CurrentStage = defaultStage;
        }

        if (CurrentStage == null ||
            hud == null ||
            resultUI == null)
        {
            Debug.LogError(
                "GameManagerの設定が不足しています"
            );

            enabled = false;
            return;
        }

        InitializeGame();

        StartCoroutine(StartGameRoutine());
    }

    private void InitializeGame()
    {
        Score = 0;
        CurrentHP = maxHP;
        CurrentGuard = maxGuard;

        RemainingTime = CurrentStage.timeLimit;
        ElapsedTime = 0f;

        IsCleared = false;
        isLeavingScene = false;

        ChangeState(GameState.Tutorial);

        hud.Initialize(this);

        NotifyStatusChanged();
    }

    private IEnumerator StartGameRoutine()
    {
        hud.SetHUDVisible(false);
        hud.SetResultVisible(false);
        hud.SetAnnouncement("");
        hud.SetTutorialVisible(true);

        // シーン遷移の完了を待つ
        while (SceneTransition.Instance != null &&
               SceneTransition.Instance.IsTransitioning)
        {
            yield return null;
        }

        yield return new WaitForSecondsRealtime(
            tutorialDuration
        );

        hud.SetTutorialVisible(false);
        hud.SetHUDVisible(true);

        ChangeState(GameState.Ready);

        hud.SetAnnouncement("READY");

        yield return new WaitForSecondsRealtime(
            readyDuration
        );

        hud.SetAnnouncement("GO!");

        yield return new WaitForSecondsRealtime(
            goDuration
        );

        hud.SetAnnouncement("");

        ChangeState(GameState.Playing);
    }

    private void Update()
    {
        if (!IsPlaying || isLeavingScene)
            return;

        ElapsedTime += Time.deltaTime;

        if (!CurrentStage.isEndless)
        {
            RemainingTime -= Time.deltaTime;

            RemainingTime = Mathf.Max(
                0f, RemainingTime
            );

            if (RemainingTime <= 0f)
            {
                bool cleared =
                    Score >= CurrentStage.targetScore;

                FinishGame(cleared);
            }
        }

        hud.UpdateTimer(this);
    }

    // ==========================
    // スコア
    // ==========================

    public void AddScore(int amount)
    {
        if (!IsPlaying || amount <= 0)
            return;

        Score += amount;

        NotifyStatusChanged();
    }

    // ==========================
    // HP
    // ==========================

    public void TakeDamage(int damage)
    {
        if (!IsPlaying || damage <= 0)
            return;

        CurrentHP = Mathf.Max(
            0, CurrentHP - damage
        );

        NotifyStatusChanged();

        if (CurrentHP <= 0)
        {
            FinishGame(false);
        }
    }

    public void Heal(int amount)
    {
        if (!IsPlaying || amount <= 0)
            return;

        CurrentHP = Mathf.Min(
            maxHP, CurrentHP + amount
        );

        NotifyStatusChanged();
    }

    // ==========================
    // ガードゲージ
    // ==========================

    public void ConsumeGuard(float amount)
    {
        if (!IsPlaying || amount <= 0f)
            return;

        CurrentGuard = Mathf.Max(
            0f, CurrentGuard - amount
        );

        NotifyStatusChanged();
    }

    public void RecoverGuard(float amount)
    {
        if (!IsPlaying || amount <= 0f)
            return;

        CurrentGuard = Mathf.Min(
            maxGuard, CurrentGuard + amount
        );

        NotifyStatusChanged();
    }

    // ==========================
    // ポーズ
    // ==========================

    public void PauseGame()
    {
        if (!IsPlaying || isLeavingScene)
            return;

        ChangeState(GameState.Paused);

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        if (State != GameState.Paused ||
            isLeavingScene)
            return;

        Time.timeScale = 1f;

        ChangeState(GameState.Playing);

        // カーソルのロックは
        // プレイヤー実装時に追加する
    }

    // ==========================
    // ゲーム終了
    // ==========================

    public void FinishGame(bool cleared)
    {
        if (!IsPlaying || isLeavingScene)
            return;

        IsCleared = cleared;

        ChangeState(GameState.Finished);

        StartCoroutine(FinishRoutine());
    }

    private IEnumerator FinishRoutine()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Time.fixedDeltaTime = defaultFixedDeltaTime;

        // HP0の場合は死亡アニメーションを再生
        if (CurrentHP <= 0)
        {
            Time.timeScale = 1f;

            yield return new WaitForSecondsRealtime(
                playerDeathDuration
            );
        }

        // ゲーム停止
        Time.timeScale = 0f;

        hud.SetAnnouncement("FINISH!");

        yield return new WaitForSecondsRealtime(
            finishDuration
        );

        hud.SetAnnouncement("");
        hud.SetHUDVisible(false);

        ChangeState(GameState.Result);

        resultUI.ShowResult(this);
    }

    // ==========================
    // シーン遷移
    // ==========================

    public void RetryGame()
    {
        if (isLeavingScene)
            return;

        // 現在のステージを維持
        GameSession.SelectStage(
            CurrentStage,
            GameSession.SelectedStageIndex
        );

        LoadScene("Game");
    }

    public void BackToStageSelect()
    {
        LoadScene("StageSelect");
    }

    private void LoadScene(string sceneName)
    {
        if (isLeavingScene)
            return;

        if (SceneTransition.Instance != null &&
            SceneTransition.Instance.IsTransitioning)
            return;

        isLeavingScene = true;

        Time.fixedDeltaTime = defaultFixedDeltaTime;

        // フェード完了まではゲームを停止
        Time.timeScale = 0f;

        if (SceneTransition.Instance != null)
        {
            SceneTransition.Instance.LoadScene(
                sceneName
            );
        }
        else
        {
            Time.timeScale = 1f;

            SceneManager.LoadScene(sceneName);
        }
    }

    // ==========================
    // 状態管理
    // ==========================

    private void ChangeState(GameState newState)
    {
        State = newState;

        OnStateChanged?.Invoke(State);
    }

    private void NotifyStatusChanged()
    {
        OnStatusChanged?.Invoke();
    }

    // ==========================
    // 動作確認用
    // ==========================

    public void DebugAddScore()
    {
        AddScore(100);
    }

    public void DebugTakeDamage()
    {
        TakeDamage(20);
    }

    public void DebugFinish()
    {
        if (!IsPlaying)
            return;

        bool cleared =
            !CurrentStage.isEndless &&
            Score >= CurrentStage.targetScore;

        FinishGame(cleared);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Time.fixedDeltaTime = defaultFixedDeltaTime;

            Instance = null;
        }
    }
}
