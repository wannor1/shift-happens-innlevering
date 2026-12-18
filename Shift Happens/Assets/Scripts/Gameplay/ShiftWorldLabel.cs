using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TextMeshPro))]
public sealed class ShiftWorldLabel : MonoBehaviour
{
    [SerializeField] private Transform playerCamera;
    [SerializeField, Min(0f)] private float fadeStart = 3.25f;
    [SerializeField, Min(0.1f)] private float fadeEnd = 6f;

    private TextMeshPro label;
    private Color tint;

    private void Awake()
    {
        label = GetComponent<TextMeshPro>();
        tint = label.color;
        if (playerCamera == null && Camera.main != null) playerCamera = Camera.main.transform;
    }

    private void LateUpdate()
    {
        if (playerCamera == null) return;

        // Teksten følger blikket og glir ut på avstand.
        float distance = Vector3.Distance(transform.position, playerCamera.position);
        float opacity = 1f - Mathf.InverseLerp(fadeStart, Mathf.Max(fadeStart + 0.01f, fadeEnd), distance);
        if (opacity > 0f) transform.rotation = playerCamera.rotation;
        Color color = new Color(tint.r, tint.g, tint.b, tint.a * opacity);
        if (label.color != color) label.color = color;
        if (label.enabled != (opacity > 0f)) label.enabled = opacity > 0f;
    }
}
