using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class AdvanceStageAfterSpeech : MonoBehaviour
{
    [FormerlySerializedAs("stages")]
    [SerializeField] private StageManager _stages;
    [FormerlySerializedAs("assistant")]
    [SerializeField] private AssistantController _assistant;
    [FormerlySerializedAs("extraDelay")]
    [SerializeField] private float _extraDelay = 0.6f;

    private Coroutine _routine;

    public void Go()
    {
        if (_routine != null) return;
        _routine = StartCoroutine(Run(_stages.CurrentIndex));
    }

    private IEnumerator Run(int stageIndex)
    {
        yield return null;
        while (_assistant != null && _assistant.IsSpeaking) yield return null;
        yield return new WaitForSeconds(_extraDelay);
        while (_assistant != null && _assistant.IsSpeaking) yield return null;

        _routine = null;
        if (_stages.CurrentIndex == stageIndex) _stages.Next();
    }

    private void OnDisable()
    {
        if (_routine != null) StopCoroutine(_routine);
        _routine = null;
    }
}
