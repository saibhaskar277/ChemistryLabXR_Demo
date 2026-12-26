using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Entry point of the molecule building tutorial. Builds the lesson dynamically
/// from <see cref="targetMolecule"/> and dispatches atom-found events to the
/// active objective.
/// </summary>
public class MoleculeObjectiveHandler : MonoBehaviour
{
    [SerializeField] private MoleculeData targetMolecule;
    [SerializeField] private BuildMoleculeUI buildUI;

    private QuestChain currentQuest;
    private SearchAtomCombinationObjective searchObjective;
    private BuildMoleculeObjective buildObjective;
    private bool lessonCreated;

    private void OnEnable()
    {
        EventManager.ListenEvent<OnAtomAddedEvent>(OnAtomAddedEventListener);
    }

    private void OnDisable()
    {
        EventManager.StopListening<OnAtomAddedEvent>(OnAtomAddedEventListener);
    }

    private void Start()
    {
        CreateLesson();
    }

    private void OnDestroy()
    {
        currentQuest?.StopQuest();
    }

    private void OnAtomAddedEventListener(OnAtomAddedEvent e)
    {
        NotifyAtomFound(e.atomType);
    }

    private void CreateLesson()
    {
        if (lessonCreated)
            return;

        if (targetMolecule == null)
        {
            Debug.LogError("[MoleculeObjectiveHandler] Target molecule is not assigned.", this);
            return;
        }

        lessonCreated = true;

        searchObjective = new SearchAtomCombinationObjective(
            $"Find atoms for {targetMolecule.moleculeType}",
            targetMolecule
        );

        buildObjective = new BuildMoleculeObjective(
            targetMolecule.moleculeType
        );

        currentQuest = new QuestChain(new List<BaseQuestObjective>
        {
            searchObjective,
            buildObjective
        });

        if (buildUI != null)
            buildUI.Initialize(targetMolecule);
        else
            Debug.LogWarning("[MoleculeObjectiveHandler] BuildMoleculeUI reference is missing.", this);

        currentQuest.StartQuest();
    }

    public void NotifyAtomFound(AtomType atomType)
    {
        searchObjective?.AtomFound(atomType);
    }
}
