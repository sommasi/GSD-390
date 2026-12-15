using UnityEngine;



// polymorphism: exercise is the base class and dorep() is virtual so the child classes can change it
public class Exercise
{
    public virtual void DoRep()
    {
        Debug.Log("Do an exercise");
    }
}

// pushup overrides dorep() because it basically is an exercise (set) that we do reps in
public class PushUp : Exercise
{
    public override void DoRep()
    {
        Debug.Log("Pushup: chest and arms");
    }
}

// same thing for squat, it just does its own version of dorep()
public class Squat : Exercise
{
    public override void DoRep()
    {
        Debug.Log("Squat: legs");
    }
}

public class WorkoutLog : MonoBehaviour
{
    // basically each workout will have a specific property
    // anyone can read reps but only this class can set it
    public int Reps {
        get;
        private set;
    }

    // start runs once when the game starts
    void Start()
    {
        // calling my method w/ a parameter, i can pass in any type of exercise
        DoSet(new PushUp());
        DoSet(new Squat());

        // to change and read the property:
        Reps = 10;
        Reps += 5;
        Debug.Log("Total reps: " + Reps);
    }

    // custom method with a parameter (like makesound(animal animal) from lecture)
    // it doesnt need to know if its a pushup or squat, it just calls dorep() and the right one runs
    void DoSet(Exercise exercise)
    {
        exercise.DoRep();
    }
}
