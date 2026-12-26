using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Maintains the atoms currently placed in the bond zone, matches them against
/// the molecule database/recipes and spawns the resulting molecule prefab.
/// </summary>
public class BondManager : MonoBehaviour
{
    [Header("Molecule Data")]
    [SerializeField] private MoleculeDatabase moleculeDatabase;

    // Legacy per-scene list kept for backwards compatibility with scenes that
    // pre-date the MoleculeDatabase asset. The database takes precedence.
    [SerializeField] private List<MoleculeData> molecules = new();

    [SerializeField] private AtomPool atomPool;

    [Header("Animation Settings")]
    [SerializeField] private float animationDuration = 0.6f;
    [SerializeField] private float zigzagStrength = 0.02f;
    [SerializeField] private float rotationSpeed = 120f;
    [SerializeField] private int zigzagFrequency = 4;

    private readonly List<AtomController> currentAtoms = new();

    private void OnEnable()
    {
        EventManager.ListenEvent<OnMoleculeInfoRequestedEvent>(OnMoleculeInfoRequested);
    }

    private void OnDisable()
    {
        EventManager.StopListening<OnMoleculeInfoRequestedEvent>(OnMoleculeInfoRequested);
    }

    public bool AddAtom(AtomController atom)
    {
        if (atom == null || currentAtoms.Contains(atom))
            return false;

        currentAtoms.Add(atom);
        TryBuildMolecule();
        return true;
    }

    public void RemoveAtom(AtomController atom)
    {
        if (atom == null)
            return;

        currentAtoms.Remove(atom);
    }

    private void OnMoleculeInfoRequested(OnMoleculeInfoRequestedEvent e)
    {
        if (e == null)
            return;

        e.moleculeData?.Invoke(FindMoleculeData(e.moleculeType));
    }

    private void TryBuildMolecule()
    {
        if (!MoleculeRecipeMatcher.TryFindMatch(GetMoleculeList(), currentAtoms, out var molecule))
            return;

        SpawnMolecule(molecule);
    }

    private void SpawnMolecule(MoleculeData molecule)
    {
        if (molecule == null)
            return;

        if (molecule.moleculePrefab == null)
        {
            Debug.LogError($"[BondManager] Molecule '{molecule.moleculeName}' has no prefab assigned.", molecule);
            return;
        }

        var spawned = Instantiate(molecule.moleculePrefab, transform.position, transform.rotation);
        StartCoroutine(AnimateMolecule(spawned));

        var consumed = currentAtoms.ToArray();
        currentAtoms.Clear();

        for (int i = 0; i < consumed.Length; i++)
        {
            if (consumed[i] != null)
                ReturnAtomToPool(consumed[i]);
        }

        EventManager.RaiseEvent(new OnMoleculeCreatedEvent(molecule));
    }

    private void ReturnAtomToPool(AtomController atom)
    {
        if (atomPool != null)
            atomPool.ReturnToPool(atom);
        else
            Destroy(atom.gameObject);
    }

    private IReadOnlyList<MoleculeData> GetMoleculeList()
    {
        if (moleculeDatabase != null)
            return moleculeDatabase.GetAllMolecules();

        return molecules;
    }

    private MoleculeData FindMoleculeData(MoleculeType type)
    {
        if (moleculeDatabase != null)
            return moleculeDatabase.GetMoleculeByType(type);

        if (molecules == null)
            return null;

        for (int i = 0; i < molecules.Count; i++)
        {
            var molecule = molecules[i];
            if (molecule != null && molecule.moleculeType == type)
                return molecule;
        }

        return null;
    }

    private IEnumerator AnimateMolecule(GameObject molecule)
    {
        if (molecule == null || animationDuration <= 0f)
            yield break;

        foreach (Transform child in molecule.transform)
        {
            StartCoroutine(AnimateChild(child));
            yield return new WaitForSeconds(0.05f);
        }
    }

    private IEnumerator AnimateChild(Transform child)
    {
        if (child == null)
            yield break;

        Vector3 originalPos = child.localPosition;
        Quaternion originalRot = child.localRotation;

        float t = 0f;
        while (t < animationDuration)
        {
            if (child == null)
                yield break;

            t += Time.deltaTime;
            float progress = Mathf.Clamp01(t / animationDuration);
            float zigzag = Mathf.Sin(progress * Mathf.PI * zigzagFrequency) * zigzagStrength;

            child.localPosition = originalPos + new Vector3(zigzag, 0f, 0f);
            child.Rotate(Vector3.up * rotationSpeed * Time.deltaTime, Space.Self);

            yield return null;
        }

        t = 0f;
        while (t < animationDuration)
        {
            if (child == null)
                yield break;

            t += Time.deltaTime;
            float progress = Mathf.Clamp01(t / animationDuration);

            child.localPosition = Vector3.Lerp(child.localPosition, originalPos, progress);
            child.localRotation = Quaternion.Slerp(child.localRotation, originalRot, progress);

            yield return null;
        }

        if (child != null)
        {
            child.localPosition = originalPos;
            child.localRotation = originalRot;
        }
    }
}
