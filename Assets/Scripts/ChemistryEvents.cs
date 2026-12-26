using System;

/// <summary>Raised when a molecule's info panel should be shown.</summary>
public sealed class OnMoleculeHoveredEvent : IGameEvent
{
    public MoleculeData moleculeData { get; }

    public OnMoleculeHoveredEvent(MoleculeData data)
    {
        moleculeData = data;
    }
}

/// <summary>Raised when the molecule info panel should be hidden.</summary>
public sealed class OnMoleculeDeselectedEvent : IGameEvent
{
}

/// <summary>Raised after a molecule prefab has been successfully created/built.</summary>
public sealed class OnMoleculeCreatedEvent : IGameEvent
{
    public MoleculeData moleculeData { get; }

    public OnMoleculeCreatedEvent(MoleculeData data)
    {
        moleculeData = data;
    }
}

/// <summary>Raised when an atom has been added to the current molecule recipe.</summary>
public readonly struct OnAtomAddedEvent : IGameEvent
{
    public AtomType atomType { get; }

    public OnAtomAddedEvent(AtomType type)
    {
        atomType = type;
    }
}

/// <summary>
/// Request/response event used to look up molecule data by type without
/// hard-wiring individual molecules to a database reference.
/// </summary>
public sealed class OnMoleculeInfoRequestedEvent : IGameEvent
{
    public MoleculeType moleculeType { get; }
    public Action<MoleculeData> moleculeData { get; }

    public OnMoleculeInfoRequestedEvent(MoleculeType type, Action<MoleculeData> data)
    {
        moleculeType = type;
        moleculeData = data;
    }
}

public sealed class OnSpeechPlayEvent : IGameEvent
{
    public string text { get; }

    public OnSpeechPlayEvent(string text)
    {
        this.text = text;
    }
}

public sealed class OnSpeechStopEvent : IGameEvent
{
}

public sealed class OnSpeechLocalizationKeyEvent : IGameEvent
{
    public LocalizationKey key { get; }

    public OnSpeechLocalizationKeyEvent(LocalizationKey key)
    {
        this.key = key;
    }
}
