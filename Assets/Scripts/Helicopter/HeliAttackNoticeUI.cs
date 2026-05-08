using UnityEngine;
using UnityEngine.UI;
using System;

public class HeliAttackNoticeUI : MonoBehaviour
{
    [Header("Refs")]
    public HeliHealth health;
    public GameObject panel;      // enable/disable this
    public Text text;             // "Heli disabled for 24.3s"

    void OnEnable()
    {
        if (!health) return;
        health.OnStallStarted += HandleStart;
        health.OnStallTick += HandleTick;
        health.OnStallEnded += HandleEnd;
    }

    void OnDisable()
    {
        if (!health) return;
        health.OnStallStarted -= HandleStart;
        health.OnStallTick -= HandleTick;
        health.OnStallEnded -= HandleEnd;
    }

    void HandleStart(float duration)
    {
        if (panel) panel.SetActive(true);
        if (text) text.text = $"Helicopter disabled for {duration:0}s";
    }

    void HandleTick(float remaining)
    {
        if (panel && text)
            text.text = $"Helicopter disabled for {Mathf.Ceil(remaining)}s";
    }

    void HandleEnd()
    {
        if (panel) panel.SetActive(false);
    }
}
