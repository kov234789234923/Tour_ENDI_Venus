using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRBaseInteractable), typeof(Rigidbody))]
public class ReturnToHome : MonoBehaviour
{
    [SerializeField] private float _dropDepth = 0.5f;
    [SerializeField] private float _maxDistance = 8f;
    [SerializeField] private float _delay = 2f;

    private XRBaseInteractable _interactable;
    private Rigidbody _rb;
    private VenusTabletStickyGrab _stickyGrab;
    private Vector3 _homePos;
    private Quaternion _homeRot;
    private float _timer;

    private void Awake()
    {
        _interactable = GetComponent<XRBaseInteractable>();
        _rb = GetComponent<Rigidbody>();
        _stickyGrab = GetComponent<VenusTabletStickyGrab>();
        _homePos = transform.position;
        _homeRot = transform.rotation;
    }

    private void Update()
    {
        if (_interactable.isSelected || (_stickyGrab != null && _stickyGrab.IsHeld))
        {
            _timer = 0f;
            return;
        }

        bool lost = transform.position.y < _homePos.y - _dropDepth
            || (transform.position - _homePos).sqrMagnitude > _maxDistance * _maxDistance;
        if (!lost)
        {
            _timer = 0f;
            return;
        }

        _timer += Time.deltaTime;
        if (_timer >= _delay) Respawn();
    }

    public void Respawn()
    {
        _timer = 0f;
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        transform.SetPositionAndRotation(_homePos, _homeRot);
    }
}
