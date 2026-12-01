using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class MiniDiceCluster : MonoBehaviour
{
    public readonly List<PhysicsDice> members = new List<PhysicsDice>();

    private DiceDragger _targetingDragger;
    private Vector3 _layoutCenter;
    private int _columns = 3;
    private float _columnSpacing = 0.07f;
    private float _rowSpacing = 0.07f;
    private bool _hasLayoutCenter;
    private bool _isTargeting;
    private bool _isVolleyActive;

    public bool IsVolleyActive => _isVolleyActive;
    public bool HasMembers
    {
        get
        {
            RemoveMissingMembers();
            return members.Count > 0;
        }
    }

    public PhysicsDice FirstMember
    {
        get
        {
            RemoveMissingMembers();
            return members.Count > 0 ? members[0] : null;
        }
    }

    public void ArrangeAt(Vector3 center, int columns, float columnSpacing, float rowSpacing, float duration)
    {
        _layoutCenter = center;
        _columns = Mathf.Max(1, columns);
        _columnSpacing = Mathf.Max(0.01f, columnSpacing);
        _rowSpacing = Mathf.Max(0.01f, rowSpacing);
        _hasLayoutCenter = true;

        RemoveMissingMembers();
        int count = members.Count;
        if (count == 0) return;

        int rows = Mathf.CeilToInt(count / (float)_columns);
        for (int i = 0; i < count; i++)
        {
            int row = i / _columns;
            int column = i % _columns;
            int columnsInRow = Mathf.Min(_columns, count - row * _columns);
            float x = (column - (columnsInRow - 1) * 0.5f) * _columnSpacing;
            float y = ((rows - 1) * 0.5f - row) * _rowSpacing;

            PhysicsDice dice = members[i];
            dice.StopMotionAndSetKinematic(true);
            RectTransform diceRect = dice.RectTransform;
            RectTransform parentRect = diceRect != null ? diceRect.parent as RectTransform : null;
            if (diceRect != null && parentRect != null)
            {
                Vector2 centerLocal = parentRect.InverseTransformPoint(center);
                diceRect.DOAnchorPos(centerLocal + new Vector2(x, y), duration).SetEase(Ease.OutQuad);
            }
            else
            {
                dice.transform.DOMove(center + new Vector3(x, 0f, y), duration).SetEase(Ease.OutQuad);
                dice.transform.DORotateQuaternion(dice.GetCurrentResultRotation(), duration).SetEase(Ease.OutQuad);
            }
        }

        DOVirtual.DelayedCall(Mathf.Max(0f, duration), CaptureMemberTrayPoses);
    }

    public void RearrangeMembers(float duration)
    {
        if (!_hasLayoutCenter) return;
        ArrangeAt(_layoutCenter, _columns, _columnSpacing, _rowSpacing, duration);
    }

    public void RemoveMember(PhysicsDice dice)
    {
        if (dice == null) return;
        members.Remove(dice);
        if (dice.miniCluster == this)
            dice.miniCluster = null;
    }

    public void OnClusterDragStart(DiceDragger dragger)
    {
        if (_isVolleyActive || dragger == null) return;

        RemoveMissingMembers();
        _targetingDragger = dragger;
        _isTargeting = true;

        foreach (PhysicsDice dice in members)
        {
            DiceDragger memberDragger = dice != null ? dice.GetComponent<DiceDragger>() : null;
            memberDragger?.CaptureTrayPose();
        }

        dragger.isDragging = true;
    }

    public void OnClusterDragUpdate()
    {
        if (_isTargeting && _targetingDragger != null)
            _targetingDragger.UpdateTargetingArrow();
    }

    public void OnClusterDragEnd(BattleTarget target)
    {
        if (!_isTargeting) return;

        _isTargeting = false;
        if (_targetingDragger != null)
            _targetingDragger.isDragging = false;
        _targetingDragger = null;
        TargetingArrow.Instance?.Hide();

        if (target != null && DiceThrower.Instance != null)
        {
            // StartCoroutine may run ProcessElementVolley through its first yield immediately.
            // Mark the cluster first so an already-invalid target cannot leave this flag stale.
            _isVolleyActive = true;
            if (DiceThrower.Instance.TryStartElementVolley(this, target))
            {
                BattleManager.Instance?.NotifyPlayerDiceTargeted(target);
                return;
            }

            _isVolleyActive = false;
        }

        ReturnMembersToTray();
    }

    public void CompleteVolley()
    {
        _isVolleyActive = false;
        _isTargeting = false;
        _targetingDragger = null;
        RemoveMissingMembers();
    }

    private void ReturnMembersToTray()
    {
        foreach (PhysicsDice dice in members)
        {
            DiceDragger dragger = dice != null ? dice.GetComponent<DiceDragger>() : null;
            dragger?.ReturnToTray(true);
        }
    }

    private void CaptureMemberTrayPoses()
    {
        foreach (PhysicsDice dice in members)
        {
            DiceDragger dragger = dice != null ? dice.GetComponent<DiceDragger>() : null;
            dragger?.CaptureTrayPose();
        }
    }

    private void RemoveMissingMembers()
    {
        members.RemoveAll(dice => dice == null);
    }
}
