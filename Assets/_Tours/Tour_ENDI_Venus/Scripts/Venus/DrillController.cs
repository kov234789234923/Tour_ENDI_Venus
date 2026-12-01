using UnityEngine;

public class DrillController : MonoBehaviour
{
    [SerializeField] private Animator _animator;

    private void Awake()
    {
        if (_animator == null) Debug.LogError("[DrillController] Назначьте Animator бура в Inspector.", this);
        if (_animator != null) _animator.speed = 0f;
    }

    private void OnEnable()
    {
        if (_animator != null) ResetDrill();
    }

    public void Play()
    {
        if (_animator != null) _animator.speed = 1f;
    }

    public void Stop()
    {
        if (_animator != null) _animator.speed = 0f;
    }

    public void ResetDrill()
    {
        if (_animator == null) return;
        _animator.speed = 0f;
        _animator.Rebind();
        if (_animator.gameObject.activeInHierarchy) _animator.Update(0f);
    }
}
