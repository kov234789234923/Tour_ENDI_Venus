using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StageSequencer : MonoBehaviour
{
    public enum AdvanceMode
    {
        Manual,
        AfterLines,
        Signal,
        Interaction
    }

    public enum EnterAction
    {
        None,
        EnterIntro,
        EnterSurfaceWithDescent,
        RaiseSun,
        StartDrill
    }

    [Serializable]
    public class Rule
    {
        public string stageId;
        public EnterAction onEnter = EnterAction.None;
        public AdvanceMode mode = AdvanceMode.AfterLines;
        public float delay = 1.5f;
        public string objectId;
        public InteractionKind kind = InteractionKind.Pressed;
    }

    [SerializeField] private StageManager _stages;
    [SerializeField] private AssistantController _assistant;
    [SerializeField] private VenusLocationSwitcher _switcher;
    [SerializeField] private DrillController _drill;
    [SerializeField] private List<Rule> _rules = new List<Rule>();

    private Rule _active;
    private Coroutine _routine;
    private bool _linesDone;

#if UNITY_EDITOR
    public void EditorSetup(StageManager stages, AssistantController assistant, VenusLocationSwitcher switcher,
        DrillController drill, List<Rule> rules)
    {
        _stages = stages;
        _assistant = assistant;
        _switcher = switcher;
        _drill = drill;
        _rules = rules;
    }
#endif

    private void Awake() => NormalizeTabletRules();

    private void NormalizeTabletRules()
    {
        foreach (var rule in _rules)
        {
            if (rule.stageId == "S06")
            {
                if (rule.mode == AdvanceMode.Manual) continue;
                Debug.LogWarning($"[StageSequencer] Правило S06 исправлено: квест ведёт SequenceMechanic, режим Manual (было {rule.mode}).", this);
                rule.mode = AdvanceMode.Manual;
                continue;
            }

            if (rule.stageId != "S09") continue;
            string expected = VenusTabletScreen.TeleportId;
            if (rule.mode == AdvanceMode.Interaction && rule.objectId == expected && rule.kind == InteractionKind.Pressed) continue;

            Debug.LogWarning($"[StageSequencer] Правило S09 исправлено: ждёт {InteractionKind.Pressed} от '{expected}' " +
                $"(было {rule.mode} / '{rule.objectId}' / {rule.kind}).", this);
            rule.mode = AdvanceMode.Interaction;
            rule.objectId = expected;
            rule.kind = InteractionKind.Pressed;
            if (rule.delay <= 0f) rule.delay = 0.5f;
        }
    }

    private void OnEnable()
    {
        if (_stages != null)
        {
            _stages.StageEntered += OnStageEntered;
            _stages.StageExited += OnStageExited;
            _stages.InteractionReceived += OnInteraction;
        }
        if (_assistant != null) _assistant.QueueEmpty += OnQueueEmpty;
        if (_switcher != null) _switcher.SurfaceReached += Signal;
    }

    private void OnDisable()
    {
        if (_stages != null)
        {
            _stages.StageEntered -= OnStageEntered;
            _stages.StageExited -= OnStageExited;
            _stages.InteractionReceived -= OnInteraction;
        }
        if (_assistant != null) _assistant.QueueEmpty -= OnQueueEmpty;
        if (_switcher != null) _switcher.SurfaceReached -= Signal;
    }

    private void OnStageEntered(StageData data)
    {
        StopRoutine();
        _linesDone = false;
        _active = data == null ? null : _rules.Find(r => r.stageId == data.stageId);
        if (_active == null) return;

        RunEnterAction(_active.onEnter);

        if (_active.mode == AdvanceMode.AfterLines)
            _routine = StartCoroutine(WaitLinesThenAdvance(_stages.CurrentIndex));
    }

    private void OnStageExited(StageData data)
    {
        StopRoutine();
        _active = null;
    }

    private void RunEnterAction(EnterAction action)
    {
        if (action == EnterAction.StartDrill)
        {
            if (_drill != null) _drill.Play();
            return;
        }
        if (_switcher == null) return;
        switch (action)
        {
            case EnterAction.EnterIntro: _switcher.EnterIntro(); break;
            case EnterAction.EnterSurfaceWithDescent: _switcher.EnterSurfaceWithDescent(); break;
            case EnterAction.RaiseSun: _switcher.RaiseSun(); break;
        }
    }

    private void OnQueueEmpty() => _linesDone = true;

    private void Signal()
    {
        if (_active == null || _active.mode != AdvanceMode.Signal) return;
        StopRoutine();
        _routine = StartCoroutine(AdvanceAfter(_active.delay, _stages.CurrentIndex));
    }

    private void OnInteraction(InteractionEvent e)
    {
        if (_active == null || _active.mode != AdvanceMode.Interaction) return;
        if (e.kind != _active.kind || e.objectId != _active.objectId) return;
        StopRoutine();
        _routine = StartCoroutine(AdvanceAfter(_active.delay, _stages.CurrentIndex));
    }

    private IEnumerator WaitLinesThenAdvance(int stageIndex)
    {
        yield return null;
        if (_assistant == null || !_assistant.IsSpeaking) _linesDone = true;
        while (!_linesDone) yield return null;
        yield return AdvanceAfter(_active.delay, stageIndex);
    }

    private IEnumerator AdvanceAfter(float seconds, int stageIndex)
    {
        yield return new WaitForSeconds(seconds);
        _routine = null;
        if (_stages.CurrentIndex == stageIndex) _stages.Next();
    }

    private void StopRoutine()
    {
        if (_routine != null) StopCoroutine(_routine);
        _routine = null;
    }
}
