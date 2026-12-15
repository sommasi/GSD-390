using System;
using UnityEngine;
using UnityEngine.InputSystem;

// rep counter: the cube is basically the barbell
// press space to lift it, every lift is a rep and uses stamina
// stamina comes back slowly, if it runs out the cube turns red and you cant lift until it recovers

// attribute: requirecomponent makes sure the cube always has a renderer (so the color change never breaks)
[RequireComponent(typeof(Renderer))]
public class RepCounter : MonoBehaviour
{
    // static: belongs to the class not one cube, so its like a lifetime rep count
    // it also stays the same if the scene reloads
    public static int TotalReps;

    // events: other scripts can listen for a rep or a failed lift without this script knowing about them
    public event Action<int> OnRep;
    public event Action OnFailedLift;

    // attributes: serializefield shows private stuff in the inspector, range gives it a slider w/ limits
    [SerializeField, Range(10f, 100f)] private float maxStamina = 50f;
    [SerializeField, Range(1f, 30f)] private float staminaPerRep = 10f;
    [SerializeField, Range(1f, 20f)] private float regenPerSecond = 8f;

    // how high the bar goes and how fast it comes back down
    [SerializeField, Range(0.5f, 3f)] private float liftHeight = 1.5f;
    [SerializeField, Range(0.5f, 10f)] private float dropSpeed = 3f;

    // the plates on the ends of the bar, they get bigger when the weight goes up
    [SerializeField] private Transform[] plates;

    // heavier weight = each rep costs more stamina
    private float weight = 1f;

    public int Reps { get; private set; }
    public float Stamina { get; private set; }
    public float MaxStamina { get { return maxStamina; } }
    public bool IsTired { get; private set; }

    private Vector3 startPos;
    private Renderer rend;
    private Color normalColor;

    void Awake()
    {
        Stamina = maxStamina;
        startPos = transform.position;

        // generics + out parameter: trygetcomponent<renderer> is generic (the type goes in the <>)
        // and it gives back the renderer through the out parameter instead of returning it
        if (TryGetComponent<Renderer>(out Renderer r))
        {
            rend = r;
            normalColor = r.material.color;
        }

        // listening to my own event just so every rep shows up in the console too
        OnRep += reps => Debug.Log("Rep " + reps + " (lifetime: " + TotalReps + ")");
    }

    // update runs every frame
    void Update()
    {
        // singleton: ask the gamemanager if the game is running (start screen / paused / game over = do nothing)
        // the null check is so this still works by itself in a scene w/o a gamemanager
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying())
        {
            return;
        }

        // new input system bc input.getkeydown breaks in unity 6
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            Lift();
        }

        // bar falls back down over time
        transform.position = Vector3.MoveTowards(transform.position, startPos, dropSpeed * Time.deltaTime);

        // stamina comes back over time, static: mathf.clamp keeps it between 0 and max
        Stamina = Mathf.Clamp(Stamina + regenPerSecond * Time.deltaTime, 0f, maxStamina);

        // once you get back to half stamina youre not tired anymore
        if (IsTired && Stamina >= maxStamina / 2f)
        {
            IsTired = false;
        }

        // red = tired, normal color = good to go
        if (rend != null)
        {
            rend.material.color = IsTired ? Color.red : normalColor;
        }
    }

    void Lift()
    {
        if (IsTired)
        {
            Debug.Log("too tired to lift");
            OnFailedLift?.Invoke();
            return;
        }

        Stamina = Mathf.Clamp(Stamina - staminaPerRep * weight, 0f, maxStamina);
        Reps++;
        TotalReps++;
        transform.position = startPos + Vector3.up * liftHeight;

        // event: tell anyone listening that a rep happened
        OnRep?.Invoke(Reps);

        // not enough stamina for another rep = tired
        if (Stamina < staminaPerRep * weight)
        {
            IsTired = true;
        }
    }

    // gamemanager calls this at the start of every set
    public void SetWeight(float w)
    {
        weight = w;
        // the bar itself is stretched, so divide by its scale or the plates come out squished
        Vector3 barScale = transform.localScale;
        foreach (Transform plate in plates)
        {
            // scale the plates so you can actually see its heavier
            plate.localScale = new Vector3(0.15f / barScale.x, 0.7f * w / barScale.y, 0.7f * w / barScale.z);
        }
    }

    // rest between sets: full stamina, reps back to 0, bar back down
    public void Refill()
    {
        Stamina = maxStamina;
        IsTired = false;
        Reps = 0;
        transform.position = startPos;
    }
}
