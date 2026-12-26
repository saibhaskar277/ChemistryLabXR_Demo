using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AtomViewItem : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text label;

    private AtomType atomType;
    private Action<AtomType> onClick;

    public void Bind(AtomViewItemData data, Action<AtomType> clickAction)
    {
        if (data == null)
            return;

        atomType = data.atomType;
        onClick = clickAction;

        if (label != null)
            label.text = data.displayName;

        if (icon != null)
            icon.sprite = data.icon;

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnPressed);
        }
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(OnPressed);
    }

    private void OnPressed()
    {
        onClick?.Invoke(atomType);
    }
}
