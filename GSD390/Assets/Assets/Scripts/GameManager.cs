using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// small game: rep counter
// win = hit the target reps before time runs out
// lose = time runs out OR you try to lift while youre tired (you dropped the bar lol)
// so you cant just spam space, you have to pace yourself
public class GameManager : MonoBehaviour
{
    // singleton: theres only ever one gamemanager, and any script can get to it w/ GameManager.Instance
    // the barbell uses this to check if the game is actually running before it lets you lift
    public static GameManager Instance { get; private set; }

    // the different states the game can be in
    public enum State { StartScreen, Playing, Paused, Over }
    public State CurrentState { get; private set; }

    // prefab: the barbell is saved as a prefab and this spawns it
    [SerializeField] private RepCounter barbellPrefab;
    [SerializeField] private Vector3 spawnPos = new Vector3(0f, 0.6f, 0f);

    [Header("UI")]
    [SerializeField] private TMP_Text statusText;     // reps / time at the top
    [SerializeField] private TMP_Text messageText;    // win / lose in the middle
    [SerializeField] private RectTransform staminaFill; // the bar that shrinks
    [SerializeField] private GameObject startPanel;   // "press space to start"
    [SerializeField] private GameObject pausePanel;   // pause menu

    [Header("Rules")]
    [SerializeField, Range(5, 50)] private int targetReps = 20;
    [SerializeField, Range(10f, 120f)] private float timeLimit = 30f;

    private RepCounter barbell;
    private float timeLeft;
    private int startFrame;

    void Awake()
    {
        // if theres already one, get rid of this copy
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        Time.timeScale = 1f;
        barbell = Instantiate(barbellPrefab, spawnPos, Quaternion.identity);

        // listening to the events from repcounter
        barbell.OnRep += CheckWin;
        barbell.OnFailedLift += DroppedBar;

        timeLeft = timeLimit;
        CurrentState = State.StartScreen;
        startPanel.SetActive(true);
        pausePanel.SetActive(false);
        messageText.text = "";
        UpdateHUD();
    }

    // repcounter asks this before reading input
    // (the frame check is so the space press that starts the game doesnt also count as a rep)
    public bool IsPlaying()
    {
        return CurrentState == State.Playing && Time.frameCount > startFrame;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        switch (CurrentState)
        {
            case State.StartScreen:
                if (kb.spaceKey.wasPressedThisFrame)
                {
                    CurrentState = State.Playing;
                    startFrame = Time.frameCount;
                    startPanel.SetActive(false);
                }
                break;

            case State.Playing:
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    SetPaused(true);
                    break;
                }

                timeLeft -= Time.deltaTime;
                if (timeLeft <= 0f)
                {
                    timeLeft = 0f;
                    EndGame(false, "Time's up!");
                }
                UpdateHUD();
                break;

            case State.Paused:
                if (kb.escapeKey.wasPressedThisFrame) SetPaused(false);
                if (kb.rKey.wasPressedThisFrame) Restart();
                break;

            case State.Over:
                if (kb.rKey.wasPressedThisFrame) Restart();
                break;
        }
    }

    void UpdateHUD()
    {
        statusText.text = "Reps: " + barbell.Reps + " / " + targetReps + "     Time: " + timeLeft.ToString("0.0");

        // shrink the stamina bar from the left
        float pct = barbell.Stamina / barbell.MaxStamina;
        staminaFill.localScale = new Vector3(pct, 1f, 1f);
    }

    void SetPaused(bool paused)
    {
        CurrentState = paused ? State.Paused : State.Playing;
        pausePanel.SetActive(paused);
        // timescale 0 freezes everything that uses deltaTime (timer, stamina, the bar falling)
        Time.timeScale = paused ? 0f : 1f;
    }

    void CheckWin(int reps)
    {
        if (CurrentState == State.Playing && reps >= targetReps)
        {
            EndGame(true, "You hit " + targetReps + " reps!");
        }
    }

    void DroppedBar()
    {
        if (CurrentState == State.Playing)
        {
            EndGame(false, "You dropped the bar!");
        }
    }

    void EndGame(bool won, string why)
    {
        CurrentState = State.Over;
        UpdateHUD();
        messageText.color = won ? Color.green : Color.red;
        messageText.text = (won ? "YOU WIN!" : "YOU LOSE") + "\n<size=60%>" + why + "\nPress R to restart</size>";
    }

    void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
