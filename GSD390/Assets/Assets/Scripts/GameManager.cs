using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// rep counter (final version)
// you go through a workout of a few sets, each set needs more reps and the weight gets heavier
// win = finish every set before its timer runs out
// lose = a set's timer runs out OR you try to lift while youre tired (you dropped the bar lol)
// theres a rest between sets where your stamina refills
public class GameManager : MonoBehaviour
{
    // singleton: theres only ever one gamemanager, and any script can get to it w/ GameManager.Instance
    // the barbell uses this to check if the game is actually running before it lets you lift
    public static GameManager Instance { get; private set; }

    // the different states the game can be in
    public enum State { StartScreen, Playing, Resting, Paused, Over }
    public State CurrentState { get; private set; }

    // scriptable object w/ the sets (reps, time, weight) so the workout isnt hardcoded
    [SerializeField] private WorkoutPlan plan;

    // prefab: the barbell is saved as a prefab and this spawns it
    [SerializeField] private RepCounter barbellPrefab;
    [SerializeField] private Vector3 spawnPos = new Vector3(0f, 0.6f, 0f);

    [Header("UI")]
    [SerializeField] private TMP_Text statusText;       // set / reps / time at the top
    [SerializeField] private TMP_Text messageText;      // win / lose / rest in the middle
    [SerializeField] private TMP_Text bestText;         // best time on the start screen
    [SerializeField] private RectTransform staminaFill; // the bar that shrinks
    [SerializeField] private GameObject startPanel;     // "press space to start"
    [SerializeField] private GameObject pausePanel;     // pause menu

    private RepCounter barbell;
    private int setIndex;
    private float timeLeft;
    private float restLeft;
    private float totalTime;   // whole workout time, for the best score
    private int startFrame;
    private State stateBeforePause;

    // playerprefs saves this even after you close the game
    private const string BestKey = "BestWorkoutTime";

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
        barbell.OnRep += CheckSetDone;
        barbell.OnFailedLift += DroppedBar;

        setIndex = 0;
        StartSet();

        CurrentState = State.StartScreen;
        startPanel.SetActive(true);
        pausePanel.SetActive(false);
        messageText.text = "";

        float best = PlayerPrefs.GetFloat(BestKey, 0f);
        bestText.text = best > 0f ? "Best time: " + best.ToString("0.0") + "s" : "No best time yet";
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
                if (kb.escapeKey.wasPressedThisFrame) { Pause(); break; }

                timeLeft -= Time.deltaTime;
                totalTime += Time.deltaTime;
                if (timeLeft <= 0f)
                {
                    timeLeft = 0f;
                    EndGame(false, "Time's up on set " + (setIndex + 1) + "!");
                }
                UpdateHUD();
                break;

            case State.Resting:
                if (kb.escapeKey.wasPressedThisFrame) { Pause(); break; }

                restLeft -= Time.deltaTime;
                messageText.text = "REST\n<size=50%>Set " + (setIndex + 1) + " is heavier... " + Mathf.CeilToInt(restLeft) + "</size>";
                if (restLeft <= 0f)
                {
                    messageText.text = "";
                    CurrentState = State.Playing;
                    startFrame = Time.frameCount;
                }
                UpdateHUD();
                break;

            case State.Paused:
                if (kb.escapeKey.wasPressedThisFrame) Resume();
                if (kb.rKey.wasPressedThisFrame) Restart();
                break;

            case State.Over:
                if (kb.rKey.wasPressedThisFrame) Restart();
                break;
        }
    }

    // sets up the current set: new timer, new weight, full stamina
    void StartSet()
    {
        WorkoutPlan.Set set = plan.sets[setIndex];
        timeLeft = set.timeLimit;
        barbell.Refill();
        barbell.SetWeight(set.weight);
    }

    void UpdateHUD()
    {
        WorkoutPlan.Set set = plan.sets[setIndex];
        statusText.text = "Set " + (setIndex + 1) + "/" + plan.sets.Count
            + "     Reps: " + barbell.Reps + " / " + set.reps
            + "     Time: " + timeLeft.ToString("0.0");

        // shrink the stamina bar from the left
        float pct = barbell.Stamina / barbell.MaxStamina;
        staminaFill.localScale = new Vector3(pct, 1f, 1f);
    }

    void Pause()
    {
        stateBeforePause = CurrentState;
        CurrentState = State.Paused;
        pausePanel.SetActive(true);
        // timescale 0 freezes everything that uses deltaTime (timer, stamina, the bar falling)
        Time.timeScale = 0f;
    }

    void Resume()
    {
        CurrentState = stateBeforePause;
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    void CheckSetDone(int reps)
    {
        if (CurrentState != State.Playing || reps < plan.sets[setIndex].reps) return;

        setIndex++;
        if (setIndex >= plan.sets.Count)
        {
            setIndex = plan.sets.Count - 1; // so the hud doesnt go out of range
            Win();
            return;
        }

        // rest before the next set
        StartSet();
        restLeft = plan.restTime;
        CurrentState = State.Resting;
    }

    void DroppedBar()
    {
        if (CurrentState == State.Playing)
        {
            EndGame(false, "You dropped the bar on set " + (setIndex + 1) + "!");
        }
    }

    void Win()
    {
        // new best time?
        float best = PlayerPrefs.GetFloat(BestKey, 0f);
        string extra = "Time: " + totalTime.ToString("0.0") + "s";
        if (best == 0f || totalTime < best)
        {
            PlayerPrefs.SetFloat(BestKey, totalTime);
            PlayerPrefs.Save();
            extra += "  NEW BEST!";
        }
        EndGame(true, "Workout complete! " + extra);
    }

    void EndGame(bool won, string why)
    {
        CurrentState = State.Over;
        UpdateHUD();
        messageText.color = won ? Color.green : Color.red;
        messageText.text = (won ? "YOU WIN!" : "YOU LOSE") + "\n<size=50%>" + why + "\nPress R to restart</size>";
    }

    void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
