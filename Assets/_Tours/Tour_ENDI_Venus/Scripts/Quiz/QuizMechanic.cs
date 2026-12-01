using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class QuizMechanic : MechanicBase
{
    [FormerlySerializedAs("data")]
    [SerializeField] private QuizData _data;
    [FormerlySerializedAs("panel")]
    [SerializeField] private QuizPanel _panel;
    [FormerlySerializedAs("assistant")]
    [SerializeField] private AssistantController _assistant;
    [FormerlySerializedAs("journal")]
    [SerializeField] private JournalService _journal;
    [FormerlySerializedAs("correctOutcome")]
    [SerializeField] private Outcome _correctOutcome;
    [FormerlySerializedAs("wrongOutcome")]
    [SerializeField] private Outcome _wrongOutcome;
    [FormerlySerializedAs("selectedSeconds")]
    [SerializeField] private float _selectedSeconds = 0.7f;
    [FormerlySerializedAs("revealSeconds")]
    [SerializeField] private float _revealSeconds = 1.6f;
    [FormerlySerializedAs("advanceStageWhenDone")]
    [SerializeField] private bool _advanceStageWhenDone = true;

    private int _chosen = -1;
    private bool _awaiting;

    public int Score { get; private set; }
    public int Total => _data != null ? _data.questions.Count : 0;
    public bool IsFinished { get; private set; }

    public event Action<int, int> Finished;

    protected override void ResetMechanic()
    {
        StopAllCoroutines();
        Score = 0;
        IsFinished = false;
        _chosen = -1;
        _awaiting = false;
        if (_panel != null) _panel.Hide();
    }

    protected override void OnStageStarted(StageData d)
    {
        if (_data == null || _panel == null || _data.questions.Count == 0)
        {
            Debug.LogError("[Quiz] Не назначены QuizData или QuizPanel, либо в данных нет вопросов.", this);
            return;
        }
        StartCoroutine(Run());
    }

    protected override void OnStageFinished(StageData d)
    {
        StopAllCoroutines();
        if (_panel != null) _panel.Hide();
    }

    protected override void Handle(InteractionEvent e)
    {
        if (!_awaiting || e.kind != InteractionKind.Pressed) return;
        if (!e.objectId.StartsWith(QuizPanel.AnswerPrefix, StringComparison.Ordinal)) return;
        if (!int.TryParse(e.objectId.Substring(QuizPanel.AnswerPrefix.Length), out int index)) return;

        _awaiting = false;
        _chosen = index;
    }

    private IEnumerator Run()
    {
        yield return WaitForAssistant();
        _panel.PlaceInFront(Camera.main != null ? Camera.main.transform : null);

        int total = _data.questions.Count;
        for (int i = 0; i < total; i++)
        {
            var q = _data.questions[i];
            _chosen = -1;
            _panel.ShowQuestion(i + 1, total, q);
            _awaiting = true;
            while (_chosen < 0) yield return null;

            int chosen = Mathf.Clamp(_chosen, 0, q.answers.Length - 1);
            bool ok = chosen == q.correctIndex;
            if (ok) Score++;

            _panel.MarkSelected(chosen);
            yield return new WaitForSeconds(_selectedSeconds);

            _outcomes.Play(BuildOutcome(ok, i + 1, q, chosen));
            _panel.Reveal(chosen, q.correctIndex);
            yield return new WaitForSeconds(_revealSeconds);
        }

        yield return Finish(total);
    }

    private Outcome BuildOutcome(bool ok, int number, QuizQuestion q, int chosen)
    {
        var source = ok ? _correctOutcome : _wrongOutcome;
        return new Outcome
        {
            kind = ok ? OutcomeKind.Correct : OutcomeKind.Wrong,
            lineId = source != null ? source.lineId : string.Empty,
            effectId = source != null ? source.effectId : string.Empty,
            journalText = $"Вопрос {number}: «{q.text}». Ответ «{q.answers[chosen]}»: {(ok ? "верно" : "неверно")}"
        };
    }

    private IEnumerator Finish(int total)
    {
        var tier = _data.GetTier(Score);
        string stageId = _stages.Current != null ? _stages.Current.stageId : "-";
        if (_journal != null) _journal.Add(stageId, $"Итог квиза: {Score} из {total} верных ответов");

        _panel.ShowResult($"Верных ответов: {Score} из {total}", tier != null ? tier.title : string.Empty);

        if (tier != null && !string.IsNullOrEmpty(tier.lineId)) _assistant.SayNow(tier.lineId);
        if (!string.IsNullOrEmpty(_data.finalLineId)) _assistant.Say(_data.finalLineId);
        yield return WaitForAssistant();

        IsFinished = true;
        _panel.Hide();
        Finished?.Invoke(Score, total);
        if (_advanceStageWhenDone) _stages.Next();
    }

    private IEnumerator WaitForAssistant()
    {
        yield return null;
        while (_assistant != null && _assistant.IsSpeaking) yield return null;
        yield return new WaitForSeconds(0.7f);
        while (_assistant != null && _assistant.IsSpeaking) yield return null;
    }
}
