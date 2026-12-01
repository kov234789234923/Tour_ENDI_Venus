using System;
using System.Collections.Generic;
using UnityEngine;

public readonly struct JournalEntry
{
    public readonly string stageId;
    public readonly string text;
    public readonly float time;

    public JournalEntry(string stageId, string text)
    {
        this.stageId = stageId;
        this.text = text;
        time = Time.time;
    }
}

public class JournalService : MonoBehaviour
{
    private readonly List<JournalEntry> _entries = new List<JournalEntry>();

    public IReadOnlyList<JournalEntry> Entries => _entries;
    public event Action<JournalEntry> Added;

    public void Add(string stageId, string text)
    {
        var e = new JournalEntry(stageId, text);
        _entries.Add(e);
        Debug.Log($"[Journal] {stageId}: {text}", this);
        Added?.Invoke(e);
    }

    public void Clear() => _entries.Clear();
}
