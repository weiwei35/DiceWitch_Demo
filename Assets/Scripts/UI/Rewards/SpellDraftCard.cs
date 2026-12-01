using UnityEngine.Events;
using UnityEngine.UI;

public class SpellDraftCard : DiceSchoolDisplay
{
    public Button selectButton;

    public void Setup(DiceAbilitySO data, UnityAction<DiceAbilitySO> callback)
    {
        ShowSchool(data);
        selectButton.onClick.RemoveAllListeners();
        selectButton.onClick.AddListener(() => callback?.Invoke(data));
    }
}
