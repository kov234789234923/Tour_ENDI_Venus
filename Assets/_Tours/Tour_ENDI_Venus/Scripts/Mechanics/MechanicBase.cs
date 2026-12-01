using System;
using UnityEngine;
using UnityEngine.Serialization;

public abstract class MechanicBase : MonoBehaviour
{
    [FormerlySerializedAs("stages")]
    [SerializeField] protected StageManager _stages;
    [FormerlySerializedAs("outcomes")]
    [SerializeField] protected OutcomePlayer _outcomes;
    [FormerlySerializedAs("activeStageIds")]
    [SerializeField] private string[] _activeStageIds;

    protected bool IsActive { get; private set; }

    protected virtual void OnEnable()
    {
        _stages.StageEntered += HandleStageEntered;
        _stages.StageExited += HandleStageExited;
        _stages.InteractionReceived += HandleInteraction;
    }

    protected virtual void OnDisable()
    {
        _stages.StageEntered -= HandleStageEntered;
        _stages.StageExited -= HandleStageExited;
        _stages.InteractionReceived -= HandleInteraction;
    }

    private void HandleStageEntered(StageData d)
    {
        IsActive = d != null && Array.IndexOf(_activeStageIds, d.stageId) >= 0;
        if (!IsActive) return;
        ResetMechanic();
        OnStageStarted(d);
    }

    private void HandleStageExited(StageData d)
    {
        if (!IsActive) return;
        IsActive = false;
        OnStageFinished(d);
    }

    private void HandleInteraction(InteractionEvent e)
    {
        if (IsActive) Handle(e);
    }

    protected abstract void Handle(InteractionEvent e);

    protected virtual void ResetMechanic() { }
    protected virtual void OnStageStarted(StageData d) { }
    protected virtual void OnStageFinished(StageData d) { }
}
