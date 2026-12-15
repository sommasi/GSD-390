using System.Collections.Generic;
using UnityEngine;

// scriptable object: the workout is saved as an asset instead of being hardcoded in the gamemanager
// so i can make a new workout (easy / hard) from the inspector without touching code
[CreateAssetMenu(fileName = "WorkoutPlan", menuName = "Rep Counter/Workout Plan")]
public class WorkoutPlan : ScriptableObject
{
    [System.Serializable]
    public class Set
    {
        public int reps = 10;
        public float timeLimit = 20f;
        // weight multiplies how much stamina each rep costs (1 = normal, 1.5 = heavier)
        [Range(0.5f, 3f)] public float weight = 1f;
    }

    public List<Set> sets = new List<Set>();

    [Tooltip("seconds of rest between sets")]
    public float restTime = 5f;
}
