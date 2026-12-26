using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs a list of objectives sequentially. Re-entrancy safe and restartable.
/// </summary>
public class QuestChain
{
    private readonly List<BaseQuestObjective> objectives;
    private int currentIndex;
    private bool started;

    public BaseQuestObjective CurrentObjective =>
        currentIndex >= 0 && currentIndex < objectives.Count ? objectives[currentIndex] : null;

    public bool IsCompleted => currentIndex >= objectives.Count;

    public QuestChain(IEnumerable<BaseQuestObjective> objectives)
    {
        this.objectives = new List<BaseQuestObjective>();
        if (objectives != null)
        {
            foreach (var objective in objectives)
            {
                if (objective != null)
                    this.objectives.Add(objective);
            }
        }
    }

    public void StartQuest()
    {
        if (started)
            StopQuest();

        started = true;
        currentIndex = 0;
        StartCurrentObjective();
    }

    /// <summary>Stops the chain and cancels the active objective.</summary>
    public void StopQuest()
    {
        var current = CurrentObjective;
        if (current != null)
        {
            current.OnCompleted -= MoveNext;
            current.CancelObjective();
        }

        started = false;
    }

    private void StartCurrentObjective()
    {
        if (IsCompleted)
            return;

        var current = CurrentObjective;
        if (current == null)
            return;

        current.OnCompleted += MoveNext;
        current.StartObjective();
    }

    private void MoveNext()
    {
        var current = CurrentObjective;
        if (current != null)
            current.OnCompleted -= MoveNext;

        currentIndex++;

        if (!IsCompleted)
            StartCurrentObjective();
        else
            Debug.Log("Quest Completed!");
    }
}
