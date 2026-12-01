using UnityEngine;
using UnityEngine.Serialization;

public class OutcomePlayer : MonoBehaviour
{
    [FormerlySerializedAs("stages")]
    [SerializeField] private StageManager _stages;
    [FormerlySerializedAs("assistant")]
    [SerializeField] private AssistantController _assistant;
    [FormerlySerializedAs("journal")]
    [SerializeField] private JournalService _journal;
    [FormerlySerializedAs("stats")]
    [SerializeField] private AttemptStats _stats;

    public void Play(Outcome o)
    {
        if (o == null) return;
        if (_stages == null || _stats == null || _assistant == null || _journal == null)
        {
            Debug.LogError("[OutcomePlayer] Назначьте StageManager, AttemptStats, AssistantController и JournalService в Inspector.", this);
            return;
        }

        string stageId = _stages.Current != null ? _stages.Current.stageId : "-";
        _stats.Record(stageId, o.kind);

        if (!string.IsNullOrEmpty(o.lineId)) _assistant.SayNow(o.lineId);
        if (!string.IsNullOrEmpty(o.effectId)) EffectRegistry.Play(o.effectId);
        if (!string.IsNullOrEmpty(o.journalText)) _journal.Add(stageId, o.journalText);
    }
}
