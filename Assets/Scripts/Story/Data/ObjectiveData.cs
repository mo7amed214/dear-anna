using UnityEngine;

// One objective in the tracker. It is "current" while every flag in requires is set and
// none of the flags in until is -- so objectives are a pure function of story state and
// can never drift out of sync with it.
[System.Serializable]
public class ObjectiveStep
{
    public int chapter;
    public string[] requires;
    public string[] until;
    [TextArea(1, 3)] public string text;
}

// The whole game's objective list in story order (Resources/Story/Objectives.asset).
[CreateAssetMenu(fileName = "Objectives", menuName = "Dear Anna/Objective List")]
public class ObjectiveData : ScriptableObject
{
    public ObjectiveStep[] steps;
}
