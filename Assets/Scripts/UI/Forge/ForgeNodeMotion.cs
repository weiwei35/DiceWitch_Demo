using System;
using UnityEngine;

/// <summary>围绕手工锚点独立漂移，只修改位置，不干涉按钮自身的缩放与旋转反馈。</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class ForgeNodeMotion : MonoBehaviour
{
    private RectTransform _rect;
    private Vector2 _basePosition;
    private Vector2 _majorAxis;
    private Vector2 _minorAxis;
    private float _majorRadius;
    private float _minorRadius;
    private float _angle;
    private float _angularSpeed;
    private bool _initialized;
    private bool _running;
    private float _motionStrength = 1f;
    private float _targetMotionStrength = 1f;
    private float _speedScale = 1f;
    private float _targetSpeedScale = 1f;

    public Vector2 BasePosition => _basePosition;

    /// <summary>每个节点只初始化一次；使用局部随机源，不改变玩法抽取的随机序列。</summary>
    public void Initialize(Vector2 basePosition, int seed, bool subdued = false)
    {
        if (_initialized) return;
        _rect = (RectTransform)transform;
        _basePosition = basePosition;
        System.Random random = new System.Random(seed);
        float orientation = (float)random.NextDouble() * Mathf.PI * 2f;
        _majorAxis = new Vector2(Mathf.Cos(orientation), Mathf.Sin(orientation));
        _minorAxis = new Vector2(-_majorAxis.y, _majorAxis.x);
        _majorRadius = Mathf.Lerp(12f, 16f, (float)random.NextDouble());
        _minorRadius = Mathf.Lerp(8f, 12f, (float)random.NextDouble());
        _angle = (float)random.NextDouble() * Mathf.PI * 2f;
        float period = Mathf.Lerp(3.8f, 6.2f, (float)random.NextDouble());
        _angularSpeed = Mathf.PI * 2f / period * (random.Next(2) == 0 ? -1f : 1f);
        _initialized = true;
        _running = true;
        SetSubdued(subdued);
        _motionStrength = _targetMotionStrength;
        _speedScale = _targetSpeedScale;
        ApplyPosition();
    }

    /// <summary>落选的历史节点只保留极轻的慢漂移；过渡不重置相位。</summary>
    public void SetSubdued(bool subdued)
    {
        _targetMotionStrength = subdued ? 0.08f : 1f;
        _targetSpeedScale = subdued ? 0.35f : 1f;
    }

    public void Pause() { _running = false; }

    public void Resume()
    {
        if (!_initialized) return;
        _running = true;
        ApplyPosition();
    }

    private void OnEnable() { Resume(); }
    private void OnDisable() { Pause(); }

    private void Update()
    {
        if (!_initialized || !_running) return;
        float blend = 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime);
        _motionStrength = Mathf.Lerp(_motionStrength, _targetMotionStrength, blend);
        _speedScale = Mathf.Lerp(_speedScale, _targetSpeedScale, blend);
        _angle = Mathf.Repeat(_angle + Time.unscaledDeltaTime * _angularSpeed * _speedScale, Mathf.PI * 2f);
        ApplyPosition();
    }

    private void ApplyPosition()
    {
        _rect.anchoredPosition = _basePosition
            + _motionStrength * (_majorAxis * (Mathf.Cos(_angle) * _majorRadius)
            + _minorAxis * (Mathf.Sin(_angle) * _minorRadius));
    }
}
