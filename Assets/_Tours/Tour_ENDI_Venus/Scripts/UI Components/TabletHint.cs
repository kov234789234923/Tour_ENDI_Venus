using TMPro;
using UnityEngine;

public class TabletHint : MonoBehaviour
{
    [SerializeField] private string _text = "Возьми планшет\nКурок или Grip на контроллере";
    [SerializeField] private float _height = 0.35f;
    [SerializeField] private float _fontSize = 0.7f;

    private VenusTabletScreen _screen;
    private TextMeshPro _label;

    private void Start()
    {
        var go = new GameObject("TabletHintLabel");
        go.transform.SetParent(transform.parent, false);
        _label = go.AddComponent<TextMeshPro>();
        _label.text = _text;
        _label.fontSize = _fontSize;
        _label.alignment = TextAlignmentOptions.Center;
        _label.color = new Color(1f, 0.85f, 0.3f);
        _label.rectTransform.sizeDelta = new Vector2(2f, 0.5f);
    }

    private void LateUpdate()
    {
        if (_label == null || Camera.main == null) return;
        if (_screen == null) _screen = GetComponent<VenusTabletScreen>();

        bool show = _screen == null || !_screen.IsHeld;
        _label.gameObject.SetActive(show);
        if (!show) return;

        _label.transform.position = transform.position + Vector3.up * _height;
        _label.transform.rotation = Quaternion.LookRotation(_label.transform.position - Camera.main.transform.position);
    }

    private void OnDisable()
    {
        if (_label != null) _label.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_label != null) Destroy(_label.gameObject);
    }
}
