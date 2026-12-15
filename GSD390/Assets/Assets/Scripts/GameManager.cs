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
    // prefab: the barbell is saved as a prefab and this spawns it
    [SerializeField] private RepCounter barbellPrefab;
    [SerializeField] private Vector3 spawnPos = new Vector3(0f, 0.6f, 0f);

    // textmeshpro text for showing reps / win / lose
    [SerializeField] private TMP_Text statusText;

    [SerializeField, Range(5, 50)] private int targetReps = 20;
    [SerializeField, Range(10f, 120f)] private float timeLimit = 30f;

    private RepCounter barbell;
    private float timeLeft;
    private bool gameOver;

    void Start()
    {
        barbell = Instantiate(barbellPrefab, spawnPos, Quaternion.identity);

        // listening to the events from repcounter
        barbell.OnRep += CheckWin;
        barbell.OnFailedLift += DroppedBar;

        timeLeft = timeLimit;
    }

    void Update()
    {
        if (gameOver)
        {
            // restart w/ R (optional but it works)
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            return;
        }

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            EndGame(false, "Time's up!");
            return;
        }

        string tired = barbell.IsTired ? "  (TIRED - don't lift!)" : "";
        statusText.text = "Reps: " + barbell.Reps + " / " + targetReps
            + "\nStamina: " + barbell.Stamina.ToString("0") + " / " + barbell.MaxStamina.ToString("0") + tired
            + "\nTime: " + timeLeft.ToString("0.0");
    }

    void CheckWin(int reps)
    {
        if (!gameOver && reps >= targetReps)
        {
            EndGame(true, "You hit " + targetReps + " reps!");
        }
    }

    void DroppedBar()
    {
        if (!gameOver)
        {
            EndGame(false, "You dropped the bar!");
        }
    }

    void EndGame(bool won, string why)
    {
        gameOver = true;
        barbell.enabled = false; // stops reading input

        statusText.color = won ? Color.green : Color.red;
        statusText.text = (won ? "YOU WIN!" : "YOU LOSE") + "\n" + why + "\nPress R to restart";
    }
}
