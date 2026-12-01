using System.Collections.Generic;
using UnityEngine;

public interface IPressPanel
{
    bool IsReady { get; }
    bool XrBound { get; set; }
    void GetButtons(List<KeyValuePair<string, GameObject>> into);
    bool PressButton(string id, out string reason);
}
