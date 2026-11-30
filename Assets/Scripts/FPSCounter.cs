using UnityEngine;
using TMPro;

// Shows a smoothed frames-per-second value on screen (proof of display speed).
public class FPSCounter : MonoBehaviour
{
    public TMP_Text label;
    float fps;

    void Start() { Application.targetFrameRate = 60; }

    void Update()
    {
        fps = Mathf.Lerp(fps, 1f / Time.unscaledDeltaTime, 0.05f);
        if (label) label.text = $"FPS: {fps:0}";
    }
}
