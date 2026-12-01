using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

public class EffectTarget : MonoBehaviour
{
    [FormerlySerializedAs("id")]
    [SerializeField] private string _id;
    public UnityEvent onPlay;

    public string Id => _id;

    private void OnEnable() => EffectRegistry.Register(this);

    private void OnDisable() => EffectRegistry.Unregister(this);

    public void Play() => onPlay.Invoke();
}
