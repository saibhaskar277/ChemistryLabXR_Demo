using UnityEngine;

/// <summary>
/// Completes when the target molecule has been successfully built and
/// announced through <see cref="OnMoleculeCreatedEvent"/>.
/// </summary>
public class BuildMoleculeObjective : BaseQuestObjective
{
    private readonly MoleculeType target;

    public BuildMoleculeObjective(MoleculeType target, string description = null)
        : base(string.IsNullOrEmpty(description) ? $"Build {target}" : description)
    {
        this.target = target;
    }

    public override void StartObjective()
    {
        base.StartObjective();
        EventManager.ListenEvent<OnMoleculeCreatedEvent>(Check);
    }

    public override void CancelObjective()
    {
        EventManager.StopListening<OnMoleculeCreatedEvent>(Check);
    }

    public override void CompleteObjective()
    {
        EventManager.StopListening<OnMoleculeCreatedEvent>(Check);
        base.CompleteObjective();
    }

    private void Check(OnMoleculeCreatedEvent e)
    {
        if (IsCompleted || e?.moleculeData == null)
            return;

        if (e.moleculeData.moleculeType == target)
            CompleteObjective();
    }
}
