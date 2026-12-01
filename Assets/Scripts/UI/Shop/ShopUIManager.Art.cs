using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ShopUIManager
{
    [Serializable]
    public class ServiceOption
    {
        public Button button;
        public Image icon;
        public GameObject highlight;
        public TMP_Text label;
        public ShopHint hint;
    }

    [Serializable]
    public class DicePickerViews
    {
        public GameObject page, details, noDice;
        public Sprite originalDieIcon;
        public Image selectedIcon, spellIcon;
        public TMP_Text nameLabel, schoolPrice, affixPrice;
        public Button school, affix;
        public ServiceOption[] slots;
        public TMP_Text[] affixRows;
        public Image[] affixIcons;
    }

    [Serializable]
    public class SchoolResetViews
    {
        public GameObject page, comparison, noChoices;
        public Image schoolIcon, currentOnlyIcon, beforeIcon, afterIcon;
        public TMP_Text currentName, beforeName, afterName, price;
        public Button back, confirm;
        public ServiceOption[] choices;
    }

    [Serializable]
    public class AffixResetViews
    {
        public GameObject page, noChoices;
        public Image icon;
        public TMP_Text target, price;
        public Button back, confirm;
        public ServiceOption[] choices;
    }

    [Header("骰子服务")]
    public DicePickerViews dicePicker;
    public SchoolResetViews schoolReset;
    public AffixResetViews affixReset;

    private enum ServicePage { Dice, School, Affix }
    private ServicePage servicePage;
    private PlayerDice selectedDie;
    private DiceSpellSO selectedSchool;
    private int selectedAffix = -1;

    private void BindServices()
    {
        for (int i = 0; i < dicePicker.slots.Length; i++)
        {
            int index = i;
            dicePicker.slots[i].button.onClick.AddListener(() => SelectDie(index));
        }
        dicePicker.school.onClick.AddListener(() => OpenReset(ServicePage.School));
        dicePicker.affix.onClick.AddListener(() => OpenReset(ServicePage.Affix));
        schoolReset.back.onClick.AddListener(BackToDice);
        affixReset.back.onClick.AddListener(BackToDice);
        schoolReset.confirm.onClick.AddListener(ConfirmSchool);
        affixReset.confirm.onClick.AddListener(ConfirmAffix);
        for (int i = 0; i < schoolReset.choices.Length; i++)
        {
            int index = i;
            schoolReset.choices[i].button.onClick.AddListener(() => SelectSchool(index));
        }
        for (int i = 0; i < affixReset.choices.Length; i++)
        {
            int index = i;
            affixReset.choices[i].button.onClick.AddListener(() => { selectedAffix = index; RefreshServices(Money); });
        }
    }

    private void ResetServices()
    {
        servicePage = ServicePage.Dice;
        selectedSchool = null;
        selectedAffix = -1;
        selectedDie = null;
        for (int i = 0; i < dicePicker.slots.Length && selectedDie == null; i++) selectedDie = DieAt(i);
    }

    private static PlayerDice DieAt(int index)
    {
        var slots = MagicCircleManager.Instance?.magicSlots;
        if (slots == null || index < 0 || index >= slots.Count) return null;
        var slot = slots[index];
        return slot != null && slot.isUnlocked ? slot.currentDice : null;
    }

    private Sprite ServiceDieIcon(PlayerDice die, DiceSpellSO school)
    {
        if (die == null) return null;
        if (die.icon != null) return die.icon;
        return school != null && school.rewardDiceIcon != null ? school.rewardDiceIcon : dicePicker.originalDieIcon;
    }

    private Sprite ServiceDieIcon(PlayerDice die) => ServiceDieIcon(die, die?.boundAbility as DiceSpellSO);

    private static string ServiceDieLabel(PlayerDice die)
    {
        return die == null ? "" : $"{die.diceName} · 当前学派：{(die.boundAbility != null ? die.boundAbility.abilityName : "无学派")}";
    }

    private void SelectDie(int index)
    {
        var die = DieAt(index);
        if (die == null) return;
        selectedDie = die;
        BackToDice();
        SetStatus(ServiceDieLabel(die), false);
    }

    private void BackToDice()
    {
        servicePage = ServicePage.Dice;
        selectedSchool = null;
        selectedAffix = -1;
        RefreshServices(Money);
    }

    private ForgeSlot ForgedSlotAt(int index)
    {
        var slots = selectedDie?.forgeSlots;
        if (slots == null || index < 0 || index >= slots.Count) return null;
        var slot = slots[index];
        return slot != null && slot.isForged && slot.affix != null ? slot : null;
    }

    private string ResetUnavailable(ServicePage page, int money)
    {
        bool school = page == ServicePage.School;
        if (school && !(selectedDie?.boundAbility is DiceSpellSO)) return "请先选择一颗已有学派的骰子。";
        if (!school && (selectedDie?.forgeSlots == null || !selectedDie.forgeSlots.Exists(s => s != null && s.isForged && s.affix != null)))
            return "请先选择一颗已有刻印启迪的骰子。";
        if (!ShopDiceAffixRules.CanChangeSchool(selectedDie)) return "这颗骰子还有未完成的冥想，请先刻印。";
        if (school ? _session.SchoolResetUsed : _session.AffixResetUsed)
            return school ? "本店已使用过学派重置。" : "本店已使用过启迪重置。";
        if (ResourceManager.Instance == null || money < (school ? _session.Config.SchoolResetPrice : _session.Config.AffixResetPrice))
            return "秘点不足。";
        return null;
    }

    private void OpenReset(ServicePage page)
    {
        string reason = ResetUnavailable(page, Money);
        if (reason != null) { SetStatus(reason, true); return; }
        selectedSchool = null;
        selectedAffix = -1;
        servicePage = page;
        RefreshServices(Money);
    }

    private void RefreshServices(int money)
    {
        dicePicker.page.SetActive(servicePage == ServicePage.Dice);
        schoolReset.page.SetActive(servicePage == ServicePage.School);
        affixReset.page.SetActive(servicePage == ServicePage.Affix);
        switch (servicePage)
        {
            case ServicePage.School: RefreshSchool(money); break;
            case ServicePage.Affix: RefreshAffix(money); break;
            default: RefreshPicker(money); break;
        }
    }

    private void RefreshPicker(int money)
    {
        for (int i = 0; i < dicePicker.slots.Length; i++)
        {
            var view = dicePicker.slots[i];
            var die = DieAt(i);
            view.button.interactable = die != null;
            view.button.image.sprite = die != null ? _art.DiceSelection.OwnedSlot : _art.DiceSelection.EmptySlot;
            SetIcon(view.icon, ServiceDieIcon(die));
            view.highlight.SetActive(die != null && die == selectedDie);
            view.hint.text = die != null ? ServiceDieLabel(die) : "空骰子槽位";
        }
        dicePicker.noDice.SetActive(selectedDie == null);
        dicePicker.details.SetActive(selectedDie != null);
        if (selectedDie == null) return;
        SetIcon(dicePicker.selectedIcon, ServiceDieIcon(selectedDie));
        SetIcon(dicePicker.spellIcon, DiceSchoolDisplay.SchoolIcon(selectedDie.boundAbility));
        dicePicker.nameLabel.text = selectedDie.diceName;
        dicePicker.schoolPrice.text = $"{_session.Config.SchoolResetPrice} 秘点";
        dicePicker.affixPrice.text = $"{_session.Config.AffixResetPrice} 秘点";
        // 不满足条件时仍可点击入口，显示当前骰子无法重置的具体原因。
        dicePicker.schoolPrice.alpha = ResetUnavailable(ServicePage.School, money) == null ? 1f : .65f;
        dicePicker.affixPrice.alpha = ResetUnavailable(ServicePage.Affix, money) == null ? 1f : .65f;
        for (int i = 0; i < dicePicker.affixRows.Length; i++)
        {
            var row = dicePicker.affixRows[i];
            row.transform.parent.gameObject.SetActive(selectedDie.forgeSlots != null && i < selectedDie.forgeSlots.Count);
            var slot = ForgedSlotAt(i);
            SetIcon(dicePicker.affixIcons[i], slot?.affix.icon);
            row.text = slot == null ? $"第 {i + 1} 轮 · 尚未刻印" : $"第 {slot.tier} 轮 · {slot.affix.affixName}";
        }
    }

    private void SelectSchool(int index)
    {
        var choices = _session.GetSchoolResetChoices(selectedDie);
        if (index < 0 || index >= choices.Count) return;
        selectedSchool = choices[index];
        RefreshServices(Money);
    }

    private void RefreshSchool(int money)
    {
        var old = selectedDie?.boundAbility as DiceSpellSO;
        SetIcon(schoolReset.schoolIcon, old?.icon);
        schoolReset.currentName.text = old != null ? $"当前：{old.abilityName}" : "";
        var icon = ServiceDieIcon(selectedDie);
        SetIcon(schoolReset.currentOnlyIcon, selectedSchool == null ? icon : null);
        schoolReset.comparison.SetActive(selectedSchool != null);
        if (selectedSchool != null)
        {
            SetIcon(schoolReset.beforeIcon, icon);
            SetIcon(schoolReset.afterIcon, ServiceDieIcon(selectedDie, selectedSchool));
            schoolReset.beforeName.text = old?.abilityName;
            schoolReset.afterName.text = selectedSchool.abilityName;
        }
        var choices = _session.GetSchoolResetChoices(selectedDie);
        schoolReset.noChoices.SetActive(choices.Count == 0);
        for (int i = 0; i < schoolReset.choices.Length; i++)
        {
            var view = schoolReset.choices[i];
            DiceSpellSO choice = i < choices.Count ? choices[i] : null;
            view.button.gameObject.SetActive(choice != null);
            if (choice == null) continue;
            SetIcon(view.icon, choice.icon);
            view.label.text = choice.abilityName;
            view.highlight.SetActive(selectedSchool == choice);
            view.hint.text = $"{choice.abilityName}：{choice.description}";
        }
        schoolReset.price.text = $"{_session.Config.SchoolResetPrice} 秘点 · 仅本店一次";
        ServiceConfirmState(schoolReset.confirm, selectedSchool != null && ResetUnavailable(ServicePage.School, money) == null);
    }

    private void RefreshAffix(int money)
    {
        SetIcon(affixReset.icon, ServiceDieIcon(selectedDie));
        affixReset.target.text = ServiceDieLabel(selectedDie);
        bool hasAny = false;
        for (int i = 0; i < affixReset.choices.Length; i++)
        {
            var view = affixReset.choices[i];
            var slot = ForgedSlotAt(i);
            view.button.gameObject.SetActive(slot != null);
            if (slot == null) continue;
            hasAny = true;
            SetIcon(view.icon, slot.affix.icon);
            view.label.text = $"第 {slot.tier} 轮 · {slot.affix.affixName}";
            view.hint.text = slot.affix.description;
            view.highlight.SetActive(i == selectedAffix);
        }
        affixReset.noChoices.SetActive(!hasAny);
        affixReset.price.text = $"{_session.Config.AffixResetPrice} 秘点 · 不退材料";
        ServiceConfirmState(affixReset.confirm, ForgedSlotAt(selectedAffix) != null && ResetUnavailable(ServicePage.Affix, money) == null);
    }

    private void ServiceConfirmState(Button button, bool ready)
    {
        button.interactable = ready;
        button.image.sprite = ready ? _art.ResetAffix.ConfirmButton : _art.ResetAffix.ConfirmDisabledButton;
    }

    private void ConfirmSchool()
    {
        var die = selectedDie;
        var choice = selectedSchool;
        if (die == null || choice == null) return;
        Confirm("确认重置学派", $"花费 {_session.Config.SchoolResetPrice} 秘点，将「{die.diceName}」改为「{choice.abilityName}」？\n不兼容的启迪将被移除，公共启迪保留。", () =>
        {
            bool success = _session.TryResetSchool(die, choice, out string message);
            BackToDice();
            SetStatus(message, !success);
        });
    }

    private void ConfirmAffix()
    {
        var die = selectedDie;
        int index = selectedAffix;
        var slot = ForgedSlotAt(index);
        if (slot == null) return;
        Confirm("确认重置启迪", $"花费 {_session.Config.AffixResetPrice} 秘点，移除第 {slot.tier} 轮的「{slot.affix.affixName}」？\n该轮可再次冥想，已投入的材料不会返还。", () =>
        {
            bool success = _session.TryResetAffix(die, index, out string message);
            BackToDice();
            SetStatus(message, !success);
        });
    }
}
