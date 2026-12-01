using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuizPanel : MonoBehaviour, IPressPanel
{
    public const string AnswerPrefix = "quiz_answer_";
    private const string Letters = "АБВГ";

    [Header("Размер")]
    [SerializeField] private Vector2 _pixelSize = new Vector2(1000f, 640f);
    [SerializeField] private float _worldScale = 0.0013f;

    [Header("Положение перед игроком")]
    [SerializeField] private float _distance = 1.3f;
    [SerializeField] private float _heightOffset = -0.05f;
    [SerializeField] private float _sideOffset = 0.5f;

    private static readonly Color Navy = new Color(0.03f, 0.05f, 0.22f);
    private static readonly Color NavyLight = new Color(0.06f, 0.10f, 0.38f);
    private static readonly Color Gold = new Color(0.95f, 0.72f, 0.20f);
    private static readonly Color Orange = new Color(1f, 0.55f, 0.10f);
    private static readonly Color Green = new Color(0.10f, 0.62f, 0.25f);
    private static readonly Color Red = new Color(0.75f, 0.12f, 0.12f);
    private static readonly Color Cyan = new Color(0.55f, 0.90f, 1f);

    private sealed class AnswerButton
    {
        public string id;
        public GameObject go;
        public Image fill;
        public TMP_Text label;
    }

    private readonly List<AnswerButton> _answers = new List<AnswerButton>();
    private Canvas _canvas;
    private TMP_Text _header;
    private TMP_Text _question;
    private int _answerCount;
    private bool _acceptInput;
    private bool _built;

    public bool IsReady => _built;
    public bool XrBound { get; set; }
    public bool IsVisible => _canvas != null && _canvas.gameObject.activeSelf;

    private void Awake() => Build();

    public void PlaceInFront(Transform head)
    {
        if (head == null) return;
        Vector3 forward = head.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();

        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 position = head.position + forward * _distance + right * _sideOffset;
        position.y = head.position.y + _heightOffset;
        transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
    }

    public void ShowQuestion(int number, int total, QuizQuestion q)
    {
        if (!_built) return;
        _canvas.gameObject.SetActive(true);
        _header.text = $"ВОПРОС {number} из {total}";
        _question.text = q.text;
        _answerCount = Mathf.Min(q.answers.Length, _answers.Count);

        for (int i = 0; i < _answers.Count; i++)
        {
            var b = _answers[i];
            bool used = i < _answerCount;
            b.go.SetActive(used);
            if (!used) continue;
            b.label.text = $"<color=#FF9A1F>{Letters[i]}:</color>  {q.answers[i]}";
            b.fill.color = NavyLight;
        }
        _acceptInput = true;
    }

    public void MarkSelected(int index)
    {
        _acceptInput = false;
        if (index >= 0 && index < _answerCount) _answers[index].fill.color = Orange;
    }

    public void Reveal(int chosen, int correct)
    {
        _acceptInput = false;
        if (chosen >= 0 && chosen < _answerCount && chosen != correct) _answers[chosen].fill.color = Red;
        if (correct >= 0 && correct < _answerCount) _answers[correct].fill.color = Green;
    }

    public void ShowResult(string title, string body)
    {
        if (!_built) return;
        _acceptInput = false;
        _canvas.gameObject.SetActive(true);
        _header.text = "ИТОГ";
        _question.text = string.IsNullOrEmpty(body) ? title : title + "\n" + body;
        foreach (var b in _answers) b.go.SetActive(false);
    }

    public void Hide()
    {
        _acceptInput = false;
        if (_canvas != null) _canvas.gameObject.SetActive(false);
    }

    public void GetButtons(List<KeyValuePair<string, GameObject>> into)
    {
        foreach (var b in _answers) into.Add(new KeyValuePair<string, GameObject>(b.id, b.go));
    }

    public bool PressButton(string id, out string reason)
    {
        reason = null;
        var b = _answers.Find(x => x.id == id);
        if (!_built || b == null)
        {
            reason = "На панели квиза нет кнопки " + id + ".";
            return false;
        }
        if (!IsVisible || !_acceptInput)
        {
            reason = "Квиз сейчас не принимает ответ (панель скрыта или ответ уже принят).";
            return false;
        }
        if (!b.go.activeSelf)
        {
            reason = "У этого вопроса нет такого варианта.";
            return false;
        }

        _acceptInput = false;
        InteractionBus.Raise(new InteractionEvent(InteractionKind.Pressed, id));
        return true;
    }

    private void Build()
    {
        if (_built) return;

        var go = new GameObject("QuizCanvas");
        go.transform.SetParent(transform, false);
        go.layer = gameObject.layer;
        go.transform.localScale = Vector3.one * _worldScale;

        _canvas = go.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.WorldSpace;
        ((RectTransform)go.transform).sizeDelta = _pixelSize;

        var frame = MakeImage(go.transform, "Frame", Gold);
        Stretch(frame.rectTransform, 0f);
        var back = MakeImage(frame.transform, "Back", Navy);
        Stretch(back.rectTransform, 6f);

        _header = MakeText(back.transform, "Header", string.Empty, 0.04f, 0.96f, 0.89f, 0.98f, 34f, Cyan, FontStyles.Bold, TextAlignmentOptions.Center);

        var questionFrame = MakeImage(back.transform, "QuestionFrame", Gold);
        Anchor(questionFrame.rectTransform, 0.04f, 0.96f, 0.52f, 0.87f);
        var questionFill = MakeImage(questionFrame.transform, "Fill", NavyLight);
        Stretch(questionFill.rectTransform, 3f);
        _question = MakeText(questionFill.transform, "Question", string.Empty, 0.03f, 0.97f, 0.05f, 0.95f, 42f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);

        for (int i = 0; i < 4; i++) _answers.Add(MakeAnswer(back.transform, i));

        go.SetActive(false);
        _built = true;
    }

    private AnswerButton MakeAnswer(Transform parent, int index)
    {
        bool right = index % 2 == 1;
        bool lower = index >= 2;
        float xMin = right ? 0.52f : 0.04f;
        float xMax = right ? 0.96f : 0.48f;
        float yMin = lower ? 0.06f : 0.28f;
        float yMax = lower ? 0.24f : 0.46f;

        var border = MakeImage(parent, "Answer_" + index, Gold);
        Anchor(border.rectTransform, xMin, xMax, yMin, yMax);

        var box = border.gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(_pixelSize.x * (xMax - xMin), _pixelSize.y * (yMax - yMin), 24f);

        var fill = MakeImage(border.transform, "Fill", NavyLight);
        Stretch(fill.rectTransform, 3f);
        var label = MakeText(fill.transform, "Label", string.Empty, 0.05f, 0.97f, 0.05f, 0.95f, 34f, Color.white, FontStyles.Bold, TextAlignmentOptions.Left);

        return new AnswerButton { id = AnswerPrefix + index, go = border.gameObject, fill = fill, label = label };
    }

    private Image MakeImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.layer = gameObject.layer;
        var image = go.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private TMP_Text MakeText(Transform parent, string name, string text, float xMin, float xMax, float yMin, float yMax,
        float size, Color color, FontStyles style, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.layer = gameObject.layer;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = alignment;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.enableAutoSizing = true;
        t.fontSizeMax = size;
        t.fontSizeMin = size * 0.45f;
        t.raycastTarget = false;
        Anchor(t.rectTransform, xMin, xMax, yMin, yMax);
        return t;
    }

    private static void Anchor(RectTransform rect, float xMin, float xMax, float yMin, float yMax)
    {
        rect.anchorMin = new Vector2(xMin, yMin);
        rect.anchorMax = new Vector2(xMax, yMax);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }
}
