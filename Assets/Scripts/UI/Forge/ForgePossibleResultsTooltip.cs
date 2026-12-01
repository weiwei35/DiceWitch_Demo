using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>可能结果的临时问号展示，概率直接来自与抽取共用的词条池。</summary>
public class ForgePossibleResultsTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [TextArea] public string content;
    private bool _hovered;
    public void OnPointerEnter(PointerEventData eventData)
    {
        _hovered = true;
        TooltipSystem.Instance?.Show(content, "可能获得的启迪");
    }
    public void OnPointerExit(PointerEventData eventData) { Clear(); }
    private void OnDisable() { Clear(); }
    private void Clear()
    {
        if (_hovered) TooltipSystem.Instance?.Hide();
        _hovered = false;
    }
}
