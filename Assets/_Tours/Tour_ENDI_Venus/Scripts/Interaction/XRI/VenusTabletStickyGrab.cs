
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable))]
public class VenusTabletStickyGrab : MonoBehaviour
{
    [Header("Настройки удержания")]
    [SerializeField] private Transform _handAnchorOverride;
    [SerializeField] private Transform _grabPoint;
    [SerializeField] private Vector3 _heldPositionOffset = new Vector3(0f, 0f, 0.02f);
    [SerializeField] private Vector3 _heldRotationOffset = Vector3.zero;

    private XRGrabInteractable _grab;
    private Rigidbody _rb;
    private VenusTabletScreen _screen;
    private Component _pendingInteractor;

    private Transform _originalParent;
    private Vector3 _originalLocalPosition;
    private Quaternion _originalLocalRotation;
    private Vector3 _originalLocalScale;

    private bool _originalIsKinematic;
    private bool _originalUseGravity;
    private bool _isHeld;
    private bool _isAttaching;
    private Coroutine _attachRoutine;

    public bool IsHeld => _isHeld;

    private void Awake()
    {
        _grab = GetComponent<XRGrabInteractable>();
        _rb = GetComponent<Rigidbody>();
        _screen = GetComponent<VenusTabletScreen>();

        _originalParent = transform.parent;
        _originalLocalPosition = transform.localPosition;
        _originalLocalRotation = transform.localRotation;
        _originalLocalScale = transform.localScale;

        if (_rb != null)
        {
            _originalIsKinematic = _rb.isKinematic;
            _originalUseGravity = _rb.useGravity;
        }

        _grab.selectEntered.AddListener(OnSelectEntered);
        _grab.selectExited.AddListener(OnSelectExited);
    }

    private void OnDestroy()
    {
        if (_grab == null) return;

        _grab.selectEntered.RemoveListener(OnSelectEntered);
        _grab.selectExited.RemoveListener(OnSelectExited);
    }

    private void OnDisable()
    {
        if (_attachRoutine != null)
        {
            StopCoroutine(_attachRoutine);
            _attachRoutine = null;
        }

        _isAttaching = false;
        _pendingInteractor = null;

        if (_isHeld) StowTablet();
    }

    private void Update()
    {
        if (_isHeld &&
            Keyboard.current != null &&
            Keyboard.current.fKey.wasPressedThisFrame)
        {
            StowTablet();
        }
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        if (_isHeld || _isAttaching) return;

        _pendingInteractor = args.interactorObject as Component;
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        if (_isHeld || _isAttaching) return;
        if (_pendingInteractor == null) return;

        _attachRoutine = StartCoroutine(AttachAfterRelease());
    }

    private IEnumerator AttachAfterRelease()
    {
        _isAttaching = true;

        yield return null;

        Transform hand = _handAnchorOverride != null
            ? _handAnchorOverride
            : _pendingInteractor != null
                ? _pendingInteractor.transform
                : null;

        if (hand == null)
        {
            _isAttaching = false;
            _attachRoutine = null;
            _pendingInteractor = null;
            yield break;
        }

        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.isKinematic = true;
            _rb.useGravity = false;
        }

        transform.SetParent(hand, false);

        if (_grabPoint != null)
        {
            Quaternion localRotation =
                Quaternion.Inverse(_grabPoint.localRotation);

            transform.localRotation =
                localRotation * Quaternion.Euler(_heldRotationOffset);

            transform.localPosition =
                -(localRotation * _grabPoint.localPosition)
                + _heldPositionOffset;
        }
        else
        {
            Debug.LogError("[Tablet] Назначьте GrabPoint в Inspector.", this);
            transform.localPosition = _heldPositionOffset;
            transform.localRotation = Quaternion.Euler(_heldRotationOffset);
        }

        _grab.enabled = false;

        _isHeld = true;
        _isAttaching = false;
        _attachRoutine = null;
        _pendingInteractor = null;

        if (_screen != null)
            _screen.SetHeldState(true);

        Debug.Log("[Tablet] Планшет закреплён в руке.", this);
    }

    public void StowTablet()
    {
        if (!_isHeld) return;

        _isHeld = false;
        _pendingInteractor = null;

        transform.SetParent(_originalParent, false);
        transform.localPosition = _originalLocalPosition;
        transform.localRotation = _originalLocalRotation;
        transform.localScale = _originalLocalScale;

        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.isKinematic = _originalIsKinematic;
            _rb.useGravity = _originalUseGravity;
        }

        _grab.enabled = true;

        if (_screen != null)
            _screen.SetHeldState(false);

        Debug.Log("[Tablet] Планшет убран.", this);
    }
}
