using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class VenusTabletScreen : MonoBehaviour, IPressPanel
{
    public const string MonitorId = "btn_monitor";
    public const string ProgramId = "btn_program_soil";
    public const string SendId = "btn_send";
    public const string TeleportId = "btn_teleport";

    [Serializable]
    private sealed class ButtonView
    {
        [SerializeField] internal string id;
        [SerializeField] internal GameObject root;
        [SerializeField] internal Image image;
        [SerializeField] internal TMP_Text label;
        [SerializeField] internal bool round;

        internal bool isAvailable;
        internal bool wasPressed;
    }

    private struct ScreenState
    {
        public bool canMonitor;
        public bool canProgram;
        public bool canSend;
        public bool canTeleport;
        public bool showProgress;
        public string status;
    }

    private static readonly Color ButtonOn = new Color(0.1f, 0.7f, 0.85f);
    private static readonly Color ButtonOff = new Color(0.1f, 0.17f, 0.2f);
    private static readonly Color LabelOn = new Color(0.01f, 0.1f, 0.13f);
    private static readonly Color LabelOff = new Color(0.4f, 0.5f, 0.55f);
    private static readonly Color RoundOff = new Color(0.35f, 0.4f, 0.45f);

    [Header("Идентификатор")]
    [SerializeField] private string _objectId = "item_venus_tablet";

    [Header("Заранее собранный UI планшета")]
    [SerializeField] private Transform _grabPoint;
    [SerializeField] private Canvas _canvas;
    [SerializeField] private TMP_Text _status;
    [SerializeField] private ButtonView[] _buttons = Array.Empty<ButtonView>();
    [SerializeField] private GameObject _progressBar;
    [SerializeField] private RectTransform _progressFill;

    [Header("Материал экрана")]
    [SerializeField] private Renderer _screenRenderer;
    [SerializeField, Min(0)] private int _screenMaterialIndex;
    [SerializeField] private Color _screenOnColor = new Color(0.1f, 0.85f, 0.95f);
    [SerializeField] private Color _screenOffColor = new Color(0.02f, 0.03f, 0.04f);
    [SerializeField, Min(0f)] private float _emission = 1.6f;

    [Header("Сценарий")]
    [SerializeField] private StageManager _manager;
    [SerializeField] private SequenceMechanic _sequence;

    private MaterialPropertyBlock _screenProperties;
    private string _stageId = string.Empty;
    private string _stepId = string.Empty;
    private float _stepStart;
    private bool _hasManager;
    private bool _held;

    public bool IsReady => _grabPoint != null && _canvas != null && _status != null
        && _progressBar != null && _progressFill != null && _screenRenderer != null
        && _buttons != null && _buttons.Length == 4 && AllButtonsAssigned();

    public bool XrBound { get; set; }
    public event Action Ready;
    public bool IsHeld => _held;

    private void Awake()
    {
        _screenProperties = new MaterialPropertyBlock();
        if (!IsReady)
            Debug.LogError("[Tablet] Не назначены ссылки на prefab UI. Запустите Tools/Venus-7/Подготовить сцену и проверить связи и проверьте Inspector.", this);
    }

    private void OnEnable()
    {
        if (!IsReady) return;

        InteractionBus.Raised += OnInteraction;
        _hasManager = _manager != null;
        if (_manager != null)
        {
            _manager.StageEntered += OnStageEntered;
            _manager.ScenarioCompleted += OnScenarioCompleted;
            _stageId = _manager.Current != null ? _manager.Current.stageId : string.Empty;
        }

        if (_sequence != null)
        {
            _sequence.StepChanged += OnStepChanged;
            _stepId = _sequence.CurrentStepId;
        }

        _held = false;
        Refresh();
        Ready?.Invoke();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        InteractionBus.Raised -= OnInteraction;
        if (_manager != null)
        {
            _manager.StageEntered -= OnStageEntered;
            _manager.ScenarioCompleted -= OnScenarioCompleted;
        }
        if (_sequence != null) _sequence.StepChanged -= OnStepChanged;
        _held = false;
        if (_canvas != null) _canvas.gameObject.SetActive(false);
        SetScreenMaterial(false);
    }

    public void SetHeldState(bool value)
    {
        _held = value;
        if (IsReady) Refresh();
    }

    public void ResetForScenario()
    {
        _held = false;
        if (IsReady) Refresh();
    }

    public void GetButtons(List<KeyValuePair<string, GameObject>> into)
    {
        if (into == null || _buttons == null) return;
        foreach (ButtonView button in _buttons)
        {
            if (button != null && button.root != null)
                into.Add(new KeyValuePair<string, GameObject>(button.id, button.root));
        }
    }

    public bool PressButton(string id, out string reason)
    {
        reason = null;
        ButtonView button = FindButton(id);
        if (!IsReady || button == null)
        {
            reason = "На планшете нет кнопки " + id + ".";
            return false;
        }

        if (!_held)
        {
            reason = "Планшет не взят в руки: сначала возьмите его (клавиша F).";
            return false;
        }

        if (!button.isAvailable)
        {
            if (button.wasPressed)
                reason = "Кнопка «" + Caption(id) + "» уже нажата, ждём следующий шаг.";
            else if (_hasManager && string.IsNullOrEmpty(_stageId))
                reason = "Кнопка «" + Caption(id) + "» сейчас неактивна: сценарий не запущен или завершён.";
            else
                reason = "Кнопка «" + Caption(id) + "» сейчас неактивна: она работает на этапе "
                    + RequiredStage(id) + ", а сейчас этап " + _stageId
                    + (string.IsNullOrEmpty(_stepId) ? "." : ", шаг «" + _stepId + "»." );
            return false;
        }

        button.isAvailable = false;
        button.wasPressed = true;
        _status.text = "Команда принята...";
        StartCoroutine(Flash(button));
        InteractionBus.Raise(new InteractionEvent(InteractionKind.Pressed, id));
        return true;
    }

    private void Update()
    {
        if (!IsReady || !_progressBar.activeSelf) return;
        float duration = _sequence != null ? _sequence.CurrentStepDuration : 0f;
        float progress = duration > 0f ? Mathf.Clamp01((Time.time - _stepStart) / duration) : 0f;
        _progressFill.anchorMax = new Vector2(progress, 1f);
    }

    private void OnInteraction(InteractionEvent interaction)
    {
        if (interaction.objectId != _objectId || interaction.kind != InteractionKind.Grabbed) return;
        _held = true;
        Refresh();
    }

    private void OnStageEntered(StageData data)
    {
        _stageId = data != null ? data.stageId : string.Empty;
        Refresh();
    }

    private void OnScenarioCompleted()
    {
        _stageId = string.Empty;
        Refresh();
    }

    private void OnStepChanged(string stepId)
    {
        _stepId = stepId;
        _stepStart = Time.time;
        Refresh();
    }

    private bool AllButtonsAssigned()
    {
        for (int i = 0; i < _buttons.Length; i++)
            if (_buttons[i] == null || string.IsNullOrEmpty(_buttons[i].id)
                || _buttons[i].root == null || _buttons[i].image == null || _buttons[i].label == null)
                return false;
        return true;
    }

    private ButtonView FindButton(string id)
    {
        if (_buttons == null) return null;
        for (int i = 0; i < _buttons.Length; i++)
            if (_buttons[i] != null && _buttons[i].id == id) return _buttons[i];
        return null;
    }

    private static string Caption(string id)
    {
        switch (id)
        {
            case MonitorId: return "Включить монитор";
            case ProgramId: return "Забор грунта";
            case TeleportId: return "Телепорт";
            default: return "Отправить на Землю";
        }
    }

    private static string RequiredStage(string id)
    {
        return id == TeleportId ? "S09" : "S06";
    }

    private static bool IsButtonAvailable(string id, ScreenState state)
    {
        switch (id)
        {
            case MonitorId: return state.canMonitor;
            case ProgramId: return state.canProgram;
            case SendId: return state.canSend;
            case TeleportId: return state.canTeleport;
            default: return false;
        }
    }

    private void Refresh()
    {
        if (!IsReady) return;

        SetScreenMaterial(_held);
        _canvas.gameObject.SetActive(_held);
        if (!_held) return;

        ScreenState state = GetScreenState();
        _status.text = state.status;
        RectTransform statusRect = _status.rectTransform;
        statusRect.anchorMin = new Vector2(0.04f, state.canTeleport ? 0.58f : 0.38f);
        statusRect.anchorMax = new Vector2(0.96f, 0.78f);

        foreach (ButtonView button in _buttons)
        {
            button.wasPressed = false;
            bool active = IsButtonAvailable(button.id, state);

            button.isAvailable = active;
            button.root.SetActive(active);
            Paint(button, active ? ButtonOn : ButtonOff, active ? LabelOn : LabelOff);
        }

        _progressBar.SetActive(state.showProgress);
        _progressFill.anchorMax = new Vector2(0f, 1f);
    }

    private ScreenState GetScreenState()
    {
        ScreenState state = new ScreenState();
        switch (_stageId)
        {
            case "S06":
                switch (_stepId)
                {
                    case "monitor_on":
                        state.canMonitor = true;
                        state.status = "Монитор выключен.\nВключи его";
                        break;
                    case "pick_program":
                        state.canProgram = true;
                        state.status = "Монитор включён.\nВыбери программу";
                        break;
                    case "drilling":
                        state.showProgress = true;
                        state.status = "Бур работает.\nИдёт забор грунта...";
                        break;
                    case "upload":
                        state.showProgress = true;
                        state.status = "Загрузка данных...";
                        break;
                    case "send":
                        state.canSend = true;
                        state.status = "Данные загружены.\nОтправь их на Землю";
                        break;
                    default:
                        state.status = _sequence != null && _sequence.IsCompleted
                            ? "Данные отправлены\nна Землю" : "Ожидание";
                        break;
                }
                break;
            case "S09":
                state.canTeleport = true;
                state.status = "Нажми на телепорт";
                break;
            case "S10":
                state.status = "Данные отправлены\nна Землю";
                break;
            case "":
                state.status = _hasManager ? "Ожидание" : "Планшет включён";
                if (!_hasManager) state.canMonitor = true;
                break;
            default:
                state.status = "Ожидание";
                break;
        }
        return state;
    }

    private static void Paint(ButtonView button, Color background, Color text)
    {
        if (button.round)
        {
            bool active = background != ButtonOff;
            button.image.color = active ? Color.white : RoundOff;
            button.label.color = active ? Color.white : LabelOff;
            return;
        }
        button.image.color = background;
        button.label.color = text;
    }

    private IEnumerator Flash(ButtonView button)
    {
        Paint(button, Color.white, LabelOn);
        yield return new WaitForSeconds(0.2f);
        if (button.root != null && !button.isAvailable)
            Paint(button, ButtonOff, LabelOff);
    }

    private void SetScreenMaterial(bool on)
    {
        if (_screenRenderer == null || _screenProperties == null) return;
        _screenRenderer.GetPropertyBlock(_screenProperties, _screenMaterialIndex);
        _screenProperties.SetColor("_BaseColor", on ? _screenOnColor * 0.25f : _screenOffColor);
        _screenProperties.SetColor("_EmissionColor", on ? _screenOnColor * _emission : Color.black);
        _screenRenderer.SetPropertyBlock(_screenProperties, _screenMaterialIndex);
    }
}
