using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Filtering;

/// <summary>
/// Connects the tablet and quiz buttons to their press handlers.
/// </summary>
public class VenusTabletXRBinder : MonoBehaviour
{
    [SerializeField] private VenusTabletScreen _tabletScreen;
    [SerializeField] private QuizPanel _quizPanel;

    private void OnEnable()
    {
        if (_tabletScreen == null) return;

        _tabletScreen.Ready += BindTablet;
        if (_tabletScreen.IsReady) BindTablet();
    }

    private void Start()
    {
        if (_quizPanel == null || !_quizPanel.IsReady)
        {
            Debug.LogError("[PanelXR] QuizPanel не назначен или ещё не готов.", this);
            return;
        }

        BindQuizPanel();
    }

    private void OnDisable()
    {
        if (_tabletScreen != null)
            _tabletScreen.Ready -= BindTablet;
    }

    private void BindTablet()
    {
        if (_tabletScreen == null || !_tabletScreen.IsReady) return;
        if (_tabletScreen.XrBound) return;

        List<KeyValuePair<string, GameObject>> buttons = new List<KeyValuePair<string, GameObject>>();
        _tabletScreen.GetButtons(buttons);

        foreach (KeyValuePair<string, GameObject> pair in buttons)
            BindExistingButton(_tabletScreen, _tabletScreen, pair.Key, pair.Value);

        _tabletScreen.XrBound = true;
    }

    private void BindQuizPanel()
    {
        if (_quizPanel.XrBound) return;

        List<KeyValuePair<string, GameObject>> buttons = new List<KeyValuePair<string, GameObject>>();
        _quizPanel.GetButtons(buttons);

        foreach (KeyValuePair<string, GameObject> pair in buttons)
        {
            GameObject button = pair.Value;
            if (button == null) continue;

            XRSimpleInteractable interactable = button.GetComponent<XRSimpleInteractable>();
            if (interactable == null)
                interactable = button.AddComponent<XRSimpleInteractable>();

            XRPokeFilter pokeFilter = button.GetComponent<XRPokeFilter>();
            if (pokeFilter == null)
                pokeFilter = button.AddComponent<XRPokeFilter>();

            BindButton(_quizPanel, _quizPanel, pair.Key, button, interactable, pokeFilter);
        }

        _quizPanel.XrBound = true;
    }

    private void BindExistingButton(IPressPanel panel, Component owner, string id, GameObject button)
    {
        if (button == null) return;

        XRSimpleInteractable interactable = button.GetComponent<XRSimpleInteractable>();
        XRPokeFilter pokeFilter = button.GetComponent<XRPokeFilter>();
        Collider buttonCollider = button.GetComponent<Collider>();

        if (interactable == null || pokeFilter == null || buttonCollider == null)
        {
            Debug.LogError("[PanelXR] На кнопке планшета " + button.name
                + " должны быть Collider, XRSimpleInteractable и XRPokeFilter.", button);
            return;
        }

        BindButton(panel, owner, id, button, interactable, pokeFilter);
    }

    private void BindButton(IPressPanel panel, Component owner, string id, GameObject button,
        XRSimpleInteractable interactable, XRPokeFilter pokeFilter)
    {
        Collider buttonCollider = button.GetComponent<Collider>();
        if (buttonCollider == null)
        {
            Debug.LogError("[PanelXR] У кнопки " + button.name + " отсутствует Collider.", button);
            return;
        }

        pokeFilter.pokeCollider = buttonCollider;
        interactable.selectEntered.AddListener(args =>
        {
            Component hand = args.interactorObject as Component;
            if (panel.PressButton(id, out string reason))
                Haptics.Select(hand);
            else
            {
                Haptics.Error(hand);
                Debug.LogWarning("[PanelXR] " + reason, owner);
            }
        });

        interactable.hoverEntered.AddListener(args =>
            Haptics.Pulse(args.interactorObject as Component, 0.1f, 0.03f));
    }
}
