
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AssistantController))]
public class AssistantEmotions : MonoBehaviour
{
    public enum Emotion
    {
        Neutral, Happy, Excited, Surprised, Worried, Thinking, Sad
    }

    private struct Look
    {
        public Color color;
        public float intensity;
        public float pulseAmount;
        public float pulseSpeed;
    }

    private static readonly Dictionary<Emotion, Look> Looks = new Dictionary<Emotion, Look>
    {
        { Emotion.Neutral,   new Look { color = new Color(1f, 0.70f, 0.25f), intensity = 1.6f, pulseAmount = 0.02f, pulseSpeed = 2f } },
        { Emotion.Happy,     new Look { color = new Color(1f, 0.90f, 0.35f), intensity = 2.2f, pulseAmount = 0.05f, pulseSpeed = 3f } },
        { Emotion.Excited,   new Look { color = new Color(1f, 0.50f, 0.15f), intensity = 2.8f, pulseAmount = 0.09f, pulseSpeed = 7f } },
        { Emotion.Surprised, new Look { color = new Color(0.6f, 0.95f, 1f), intensity = 2.6f, pulseAmount = 0.12f, pulseSpeed = 10f } },
        { Emotion.Worried,   new Look { color = new Color(1f, 0.25f, 0.15f), intensity = 2.0f, pulseAmount = 0.06f, pulseSpeed = 12f } },
        { Emotion.Thinking,  new Look { color = new Color(0.65f, 0.5f, 1f), intensity = 1.5f, pulseAmount = 0.03f, pulseSpeed = 1.5f } },
        { Emotion.Sad,       new Look { color = new Color(0.25f, 0.4f, 1f), intensity = 1.0f, pulseAmount = 0.02f, pulseSpeed = 1f } }
    };

    private static readonly Dictionary<string, Emotion> ByLine = new Dictionary<string, Emotion>
    {
        { "S01_L01", Emotion.Happy },
        { "S03_L01", Emotion.Worried },
        { "S04_L01", Emotion.Thinking },
        { "S05_L01", Emotion.Excited },
        { "S05_L02", Emotion.Surprised },
        { "S06_L01", Emotion.Excited },
        { "S09_L01", Emotion.Happy },
        { "S09_L02", Emotion.Excited },
        { "S10_L01", Emotion.Happy },
        { "S11_L01", Emotion.Sad },
        { "S11_L02", Emotion.Happy },
        { "S11_L03", Emotion.Excited },
        { "S12_L01", Emotion.Excited }
    };

    private static readonly int[] ScreenIndex = { 0, 1, 14, 5, 9, 6, 8 };

    [SerializeField] private AssistantController _assistant;
    [SerializeField] private Light _glow;
    [SerializeField] private NeuroScreenEmotion _screen;

    private readonly List<Material> _materialInstances = new List<Material>();
    private readonly List<Material> _emissionMaterials = new List<Material>();

    private Emotion _current = Emotion.Neutral;
    private Color _color;
    private float _intensity;

    public Emotion Current => _current;

    private void Awake()
    {
        if (_assistant == null)
            _assistant = GetComponent<AssistantController>();

        FindScreen();

        if (_glow == null)
            _glow = GetComponentInChildren<Light>(true);

        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.GetComponentInParent<Canvas>() != null)
                continue;

            foreach (Material material in renderer.materials)
            {
                if (material == null)
                    continue;

                _materialInstances.Add(material);

                if (material.HasProperty("_EmissionColor"))
                {
                    material.EnableKeyword("_EMISSION");
                    _emissionMaterials.Add(material);
                }
            }
        }

        _color = Looks[Emotion.Neutral].color;
        _intensity = Looks[Emotion.Neutral].intensity;

        SetEmotion(Emotion.Neutral);
    }

    private void FindScreen()
    {
        if (_screen == null)
            _screen = GetComponentInChildren<NeuroScreenEmotion>(true);

        Renderer monitor = null;

        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.name.Contains("Monitor"))
            {
                monitor = renderer;
                break;
            }
        }

        if (_screen == null && monitor != null)
            _screen = gameObject.AddComponent<NeuroScreenEmotion>();

        if (_screen == null)
        {
            Debug.LogError("AssistantEmotions: экран робота не найден.", this);
            return;
        }

        if (_screen.ScreenRenderer == null && monitor != null)
            _screen.Configure(monitor, new Vector2(0.500035f, 0.50681f), 0.99191f);

        if (_screen.ScreenRenderer == null)
            Debug.LogError("AssistantEmotions: не назначен Screen Renderer.", this);
    }

    private void OnEnable()
    {
        _assistant.LineStarted += OnLineStarted;
        _assistant.QueueEmpty += OnQueueEmpty;
    }

    private void OnDisable()
    {
        _assistant.LineStarted -= OnLineStarted;
        _assistant.QueueEmpty -= OnQueueEmpty;
    }

    private void OnDestroy()
    {
        foreach (Material material in _materialInstances)
            Destroy(material);

        _materialInstances.Clear();
        _emissionMaterials.Clear();
    }

    public void SetEmotion(Emotion emotion)
    {
        if (!Looks.ContainsKey(emotion))
            emotion = Emotion.Neutral;

        _current = emotion;

        if (_screen != null)
            _screen.SetEmotion(ScreenIndex[(int)emotion]);
    }

    private void OnLineStarted(string id)
    {
        if (ByLine.TryGetValue(id, out Emotion emotion))
            SetEmotion(emotion);
        else
            SetEmotion(Emotion.Neutral);
    }

    private void OnQueueEmpty()
    {
        SetEmotion(Emotion.Neutral);
    }

    private void Update()
    {
        Look look = Looks[_current];

        float dt = Time.deltaTime;
        float pulse = Mathf.Sin(Time.time * look.pulseSpeed);

        _color = Color.Lerp(_color, look.color, dt * 5f);
        _intensity = Mathf.Lerp(_intensity, look.intensity, dt * 5f);

        if (_glow != null)
        {
            _glow.color = _color;
            _glow.intensity = _intensity *
                (1f + pulse * (0.1f + look.pulseAmount * 3f));
        }

        Color emission = _color *
            (0.6f + 0.4f * (pulse * 0.5f + 0.5f));

        foreach (Material material in _emissionMaterials)
            material.SetColor("_EmissionColor", emission);
    }
}
