using UnityEngine;

public class DrillController : MonoBehaviour
{
    [SerializeField] private Animator _animator;

    private void Awake()
    {
        if (_animator == null) _animator = GetComponentInChildren<Animator>();
        if (_animator != null) _animator.speed = 0f;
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
        if (!_animator.gameObject.activeInHierarchy) return;
        _animator.Rebind();
        _animator.Update(0f);
    }
}
