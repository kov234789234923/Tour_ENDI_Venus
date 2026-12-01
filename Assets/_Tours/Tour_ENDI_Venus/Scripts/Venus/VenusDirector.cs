using System.Collections;
using UnityEngine;

public class VenusDirector : MonoBehaviour
{
    [Header("Этапы")]
    [SerializeField] private StageManager _stages;
    [SerializeField] private AttemptStats _stats;
    [SerializeField] private JournalService _journal;
    [SerializeField] private string _resetStage = "S01";
    [SerializeField] private string _endStage = "S10";
    [SerializeField] private string _dropStage = "S05";
    [SerializeField] private string _questStage = "S06";

    [Header("Игрок и помощник")]
    [SerializeField] private Transform _player;
    [SerializeField] private Transform _assistant;
    [SerializeField] private ScreenFader _fader;
    [SerializeField] private Transform _questSpawn;
    [SerializeField] private Transform _assistantQuestPoint;

    [Header("Объекты поверхности")]
    [SerializeField] private GameObject _lander;
    [SerializeField] private GameObject _tablet;
    [SerializeField] private VenusTabletScreen _tabletScreen;
    [SerializeField] private GameObject _drill;
    [SerializeField] private GameObject _tabletStand;

    [Header("Падение аппарата")]
    [SerializeField] private float _dropHeight = 50f;
    [SerializeField] private float _gravity = 8.87f;
    [SerializeField] private float _maxFallSpeed = 16f;
    [SerializeField] private float _fadeSeconds = 0.8f;

    private Vector3 _landerEnd;
    private Quaternion _landerRot;
    private Coroutine _drop;
    private Coroutine _move;


    private void Awake()
    {
        int items = LayerMask.NameToLayer("Items");
        int playerLayer = LayerMask.NameToLayer("Player");
        if (items >= 0 && playerLayer >= 0) Physics.IgnoreLayerCollision(items, playerLayer, true);

        if (_lander != null)
        {
            _landerEnd = _lander.transform.position;
            _landerRot = _lander.transform.rotation;
        }
        FixSkinned(_drill);
        if (_tabletScreen == null)
            Debug.LogError("[VenusDirector] Назначьте VenusTabletScreen в Inspector.", this);
        HideQuestObjects();
    }

    private void OnEnable()
    {
        if (_stages != null) _stages.StageEntered += OnStageEntered;
    }

    private void OnDisable()
    {
        if (_drop != null) StopCoroutine(_drop);
        if (_move != null) StopCoroutine(_move);
        _drop = null;
        _move = null;
        if (_stages != null) _stages.StageEntered -= OnStageEntered;
    }

    private void OnStageEntered(StageData data)
    {
        if (data == null) return;
        string id = data.stageId;

        if (id == _resetStage)
        {
            ResetWorld();
            if (_stats != null) _stats.ResetAll();
            if (_journal != null) _journal.Clear();
        }
        else if (id == _endStage) ResetWorld();
        else if (id == _dropStage) DropLander();
        else if (id == _questStage) BeginQuest();
    }

    private void ResetWorld()
    {
        if (_drop != null) StopCoroutine(_drop);
        if (_move != null) StopCoroutine(_move);
        _drop = null;
        _move = null;
        if (_tabletScreen != null) _tabletScreen.ResetForScenario();
        HideQuestObjects();
        if (_lander != null) _lander.transform.SetPositionAndRotation(_landerEnd, _landerRot);
    }

    private void HideQuestObjects()
    {
        SetActive(_lander, false);
        SetActive(_tablet, false);
        SetActive(_tabletStand, false);
        SetActive(_drill, false);
    }

    private void DropLander()
    {
        if (_lander == null) return;
        if (_drop != null) StopCoroutine(_drop);
        _drop = StartCoroutine(DropRoutine());
    }

    private IEnumerator DropRoutine()
    {
        Transform t = _lander.transform;
        _lander.SetActive(true);
        t.SetPositionAndRotation(_landerEnd + Vector3.up * _dropHeight, _landerRot);

        float speed = 0f;
        float time = 0f;
        while (t.position.y > _landerEnd.y)
        {
            time += Time.deltaTime;
            speed = Mathf.Min(speed + _gravity * Time.deltaTime, _maxFallSpeed);
            float remaining = t.position.y - _landerEnd.y;
            float brake = Mathf.Clamp01(remaining / 8f);
            Vector3 p = t.position;
            p.y = Mathf.Max(_landerEnd.y, p.y - speed * Mathf.Lerp(0.35f, 1f, brake) * Time.deltaTime);
            t.position = p;
            t.rotation = _landerRot * Quaternion.Euler(Mathf.Sin(time * 1.3f) * 4f * brake, 0f, Mathf.Cos(time * 0.9f) * 4f * brake);
            yield return null;
        }

        foreach (float h in new[] { 0.3f, 0.1f })
        {
            float u = 0f;
            while (u < 1f)
            {
                u += Time.deltaTime / 0.35f;
                Vector3 p = _landerEnd;
                p.y += Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI) * h;
                t.position = p;
                yield return null;
            }
        }
        t.SetPositionAndRotation(_landerEnd, _landerRot);
        _drop = null;
    }

    private void BeginQuest()
    {
        if (_move != null) StopCoroutine(_move);
        _move = StartCoroutine(BeginRoutine());
    }

    private IEnumerator BeginRoutine()
    {
        if (_fader != null) yield return _fader.FadeTo(1f, _fadeSeconds);

        if (_drop != null)
        {
            StopCoroutine(_drop);
            _drop = null;
        }
        if (_lander != null)
        {
            _lander.SetActive(true);
            _lander.transform.SetPositionAndRotation(_landerEnd, _landerRot);
        }
        Place(_player, _questSpawn);
        Place(_assistant, _assistantQuestPoint);
        SetActive(_drill, true);
        SetActive(_tabletStand, true);
        SetActive(_tablet, true);

        if (_fader != null) yield return _fader.FadeTo(0f, _fadeSeconds);
        _move = null;
    }

    public static void FixSkinned(GameObject root)
    {
        if (root == null) return;
        foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            smr.updateWhenOffscreen = true;
        }
        foreach (var a in root.GetComponentsInChildren<Animator>(true)) a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    }

    private static void SetActive(GameObject go, bool value)
    {
        if (go != null) go.SetActive(value);
    }

    private static void Place(Transform target, Transform point)
    {
        if (target == null || point == null) return;
        var cc = target.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        target.SetPositionAndRotation(point.position, point.rotation);
        if (cc != null) cc.enabled = true;
    }
}
