using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

public class SequenceMechanic : MechanicBase
{
    [Serializable]
    public class Requirement
    {
        public InteractionKind kind = InteractionKind.Pressed;
        public string objectId;
    }

    [Serializable]
    public class Step
    {
        public string id;
        public List<Requirement> requires = new List<Requirement>();
        public float autoCompleteSeconds;
        public Behaviour[] unlockOnEnter;
        public Behaviour[] lockOnComplete;
        public UnityEvent onEnter;
        public UnityEvent onComplete;
        public Outcome onCompleteOutcome;
    }

    [FormerlySerializedAs("steps")]
    [SerializeField] private List<Step> _steps = new List<Step>();
    [FormerlySerializedAs("onSequenceCompleted")]
    [SerializeField] private UnityEvent _onSequenceCompleted;

    private readonly HashSet<string> _seen = new HashSet<string>();
    private int _index = -1;
    private bool _isCompleting;

    public bool IsCompleted { get; private set; }
    public string CurrentStepId => _index >= 0 && _index < _steps.Count ? _steps[_index].id : string.Empty;

    public float CurrentStepDuration =>
        _index >= 0 && _index < _steps.Count && _steps[_index].requires.Count == 0 ? _steps[_index].autoCompleteSeconds : 0f;

    public event Action<string> StepChanged;

    protected override void ResetMechanic()
    {
        StopAllCoroutines();
        IsCompleted = false;
        _isCompleting = false;
        _seen.Clear();
        foreach (var s in _steps)
        {
            SetEnabled(s.unlockOnEnter, false);
            SetEnabled(s.lockOnComplete, false);
        }
        _index = -1;
        Advance();
    }

    protected override void OnStageFinished(StageData d)
    {
        StopAllCoroutines();
        _seen.Clear();
        _index = -1;
        IsCompleted = false;
        _isCompleting = false;

        foreach (Step step in _steps)
        {
            SetEnabled(step.unlockOnEnter, false);
            SetEnabled(step.lockOnComplete, false);
        }
    }

    protected override void Handle(InteractionEvent e)
    {
        if (_index < 0 || _index >= _steps.Count) return;
        var step = _steps[_index];
        if (step.requires.Count == 0) return;

        foreach (var r in step.requires)
        {
            if (r.kind != e.kind || r.objectId != e.objectId) continue;
            _seen.Add(r.kind + ":" + r.objectId);
            break;
        }
        int requiredCount = 0;
        foreach (Requirement requirement in step.requires)
        {
            if (requirement != null)
                requiredCount++;
        }

        if (_seen.Count >= requiredCount) Complete();
    }

    private void Advance()
    {
        _isCompleting = false;
        _index++;
        _seen.Clear();

        if (_index >= _steps.Count)
        {
            IsCompleted = true;
            StepChanged?.Invoke(string.Empty);
            _onSequenceCompleted.Invoke();
            return;
        }

        var step = _steps[_index];
        SetEnabled(step.unlockOnEnter, true);
        step.onEnter.Invoke();
        StepChanged?.Invoke(step.id);
        if (step.requires.Count == 0) StartCoroutine(CompleteAfter(step.autoCompleteSeconds));
    }

    private IEnumerator CompleteAfter(float seconds)
    {
        if (seconds > 0f) yield return new WaitForSeconds(seconds);
        else yield return null;
        Complete();
    }

    private void Complete()
    {
        if (_isCompleting || IsCompleted || _index < 0 || _index >= _steps.Count)
            return;

        _isCompleting = true;
        var step = _steps[_index];
        SetEnabled(step.lockOnComplete, false);
        step.onComplete.Invoke();
        if (step.onCompleteOutcome != null && !step.onCompleteOutcome.IsEmpty) _outcomes.Play(step.onCompleteOutcome);
        Advance();
    }

    private static void SetEnabled(Behaviour[] items, bool value)
    {
        if (items == null) return;
        foreach (var b in items)
        {
            if (b != null) b.enabled = value;
        }
    }
}
