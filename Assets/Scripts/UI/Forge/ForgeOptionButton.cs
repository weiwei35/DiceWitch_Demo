using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>启迪节点的选择和提示；刻印由主面板的确认按钮完成。</summary>
public class ForgeOptionButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Image iconImage;
    public Button attachButton;
    public Image selectionImage;
    public CanvasGroup group;

    private ForgeInspiration _inspiration;
    private bool _selectable;

    public ForgeAffixSO Affix => _inspiration != null ? _inspiration.affix : null;
    public ForgeInspiration Inspiration => _inspiration;

    public void Setup(ForgeInspiration inspiration, bool selectable)
    {
        _inspiration = inspiration;
        _selectable = selectable && inspiration != null && inspiration.affix != null && !inspiration.isCommitted;
        if (iconImage != null)
        {
            iconImage.sprite = Affix != null ? Affix.icon : null;
            iconImage.enabled = iconImage.sprite != null;
        }
        if (attachButton != null)
        {
            attachButton.onClick.RemoveListener(OnClicked);
            attachButton.onClick.AddListener(OnClicked);
            attachButton.interactable = _selectable;
        }
    }

    public void SetSelected(bool selected)
    {
        if (selectionImage != null) selectionImage.enabled = selected;
    }

    public void SetDimmed(bool dimmed)
    {
        if (group != null) group.alpha = dimmed ? 0.38f : 1f;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        ForgeAffixSO affix = Affix;
        if (affix == null || TooltipSystem.Instance == null) return;
        string qualityName = affix.tier == 3 ? "金" : affix.tier == 2 ? "银" : "铜";
        StringBuilder content = new StringBuilder();
        content.Append("<color=#CABAA7>品质：").Append(qualityName).Append("</color>");
        if (_inspiration.isCommitted) content.Append("  ·  已刻印");
        if (!string.IsNullOrEmpty(affix.description))
            content.Append("\n\n").Append(affix.description);
        if (!string.IsNullOrEmpty(affix.lore))
            content.Append("\n\n<color=#B2ACA4><i>").Append(affix.lore).Append("</i></color>");
        TooltipSystem.Instance.Show(content.ToString(), affix.affixName);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        TooltipSystem.Instance?.Hide();
    }

    private void OnClicked()
    {
        if (!_selectable) return;
        TooltipSystem.Instance?.Hide();
        ForgeUIManager.Instance?.OnOptionSelected(_inspiration);
    }
}
