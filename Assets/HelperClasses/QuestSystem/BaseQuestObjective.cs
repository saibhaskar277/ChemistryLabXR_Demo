using System;
using UnityEngine;

/// <summary>
/// Base class for quest objectives. Completion is idempotent: calling
/// <see cref="CompleteObjective"/> more than once only raises OnCompleted once.
/// Objectives that subscribe to events should override <see cref="CancelObjective"/>
/// to release their subscriptions.
/// </summary>
public abstract class BaseQuestObjective : IQuest
{
    public string Description { get; protected set; }
    public bool IsCompleted { get; protected set; }

    public event Action OnCompleted;

    protected BaseQuestObjective(string description)
    {
        Description = description;
    }

    public virtual void StartObjective()
    {
        IsCompleted = false;
    }

    public virtual void CompleteObjective()
    {
        if (IsCompleted)
            return;

        IsCompleted = true;
        OnCompleted?.Invoke();
    }

    /// <summary>Stops the objective without completing it and releases resources.</summary>
    public virtual void CancelObjective()
    {
    }
}

public interface IQuest
{
    string Description { get; }
    bool IsCompleted { get; }

    void StartObjective();
    void CompleteObjective();
    void CancelObjective();
}
