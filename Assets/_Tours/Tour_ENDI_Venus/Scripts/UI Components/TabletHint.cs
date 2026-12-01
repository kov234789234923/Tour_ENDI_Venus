using TMPro;
using UnityEngine;

/// <summary>Positions the pre-authored hint label toward the player's head camera.</summary>
public sealed class TabletHint : MonoBehaviour
{
    [SerializeField] private string _text = "Возьми планшет\nКурок или Grip на контроллере";
    [SerializeField] private float _height = 0.35f;
    [SerializeField] private float _fontSize = 0.7f;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private Transform _headCamera;

    private VenusTabletScreen _screen;

    private void Awake()
    {
        _screen = GetComponent<VenusTabletScreen>();
        if (_label == null)
        {
            Debug.LogError("[TabletHint] Назначьте TabletHintLabel в Inspector. Runtime-создание текста отключено.", this);
            enabled = false;
            return;
        }

        _label.text = _text;
        _label.fontSize = _fontSize;
        _label.alignment = TextAlignmentOptions.Center;
        _label.color = new Color(1f, 0.85f, 0.3f);
    }

    private void Start()
    {
        if (_headCamera == null && Camera.main != null)
            _headCamera = Camera.main.transform;
    }

    private void LateUpdate()
    {
        if (_label == null || _headCamera == null) return;

        bool show = _screen == null || !_screen.IsHeld;
        if (_label.gameObject.activeSelf != show)
            _label.gameObject.SetActive(show);
        if (!show) return;

        Transform labelTransform = _label.transform;
        labelTransform.position = transform.position + Vector3.up * _height;
        Vector3 direction = labelTransform.position - _headCamera.position;
        if (direction.sqrMagnitude > 0.0001f)
            labelTransform.rotation = Quaternion.LookRotation(direction);
    }

    private void OnDisable()
    {
        if (_label != null) _label.gameObject.SetActive(false);
    }
}
