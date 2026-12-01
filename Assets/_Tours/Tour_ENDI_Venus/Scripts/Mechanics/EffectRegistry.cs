using System.Collections.Generic;
using UnityEngine;

public static class EffectRegistry
{
    private static readonly Dictionary<string, List<EffectTarget>> Map = new Dictionary<string, List<EffectTarget>>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Map.Clear();

    public static void Register(EffectTarget t)
    {
        if (string.IsNullOrEmpty(t.Id)) return;
        if (!Map.TryGetValue(t.Id, out var list)) Map[t.Id] = list = new List<EffectTarget>();
        if (!list.Contains(t)) list.Add(t);
    }

    public static void Unregister(EffectTarget t)
    {
        if (!string.IsNullOrEmpty(t.Id) && Map.TryGetValue(t.Id, out var list)) list.Remove(t);
    }

    public static void Play(string id)
    {
        if (Map.TryGetValue(id, out var list) && list.Count > 0)
        {
            foreach (var t in list.ToArray()) t.Play();
        }
        else
        {
            Debug.LogWarning($"[Effect] Нет активного эффекта '{id}'");
        }
    }
}
