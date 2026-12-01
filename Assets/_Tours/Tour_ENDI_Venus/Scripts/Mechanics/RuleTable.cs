using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "VR Scenario/Rule Table", fileName = "Rules_")]
public class RuleTable : ScriptableObject
{
    [Serializable]
    public class Row
    {
        public string a;
        public string b;
        public Outcome outcome;
    }

    [FormerlySerializedAs("rows")]
    [SerializeField] private List<Row> _rows = new List<Row>();
    [FormerlySerializedAs("fallback")]
    [SerializeField] private Outcome _fallback;

    public bool TryGet(string a, string b, out Outcome outcome)
    {
        foreach (var r in _rows)
        {
            if (r.a == a && r.b == b)
            {
                outcome = r.outcome;
                return true;
            }
        }
        outcome = _fallback;
        return false;
    }

    [ContextMenu("Проверить таблицу")]
    private void Validate()
    {
        var seen = new HashSet<string>();
        int errors = 0;
        foreach (var r in _rows)
        {
            if (!seen.Add(r.a + "|" + r.b))
            {
                Debug.LogError($"Повтор пары ({r.a}, {r.b})", this);
                errors++;
            }
        }
        Debug.Log(errors == 0 ? $"Правила в порядке: {_rows.Count} строк" : $"Ошибок: {errors}", this);
    }
}
