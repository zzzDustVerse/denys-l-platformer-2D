
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraZoom : MonoBehaviour
{
    [Header("Zoom Settings")]
    [SerializeField] private float normalZoom = 5f;
    [SerializeField] private float zoomedInSize = 2.5f;

    [Header("Smooth Animation")]
    [SerializeField] private float smoothTime = 0.25f;

    [Header("Debounce")]
    [SerializeField] private float debounceTime = 1f;

    private Camera cam;
    private float targetZoom;
    private float zoomVelocity;

    private float lastSwitchTime = -Mathf.Infinity;
    private bool isZoomed = false;

    private void Awake()
    {
        cam = GetComponent<Camera>();

        if (!cam.orthographic)
        {
            Debug.LogError("CameraZoom requires an Orthographic Camera!");
            enabled = false;
            return;
        }

        normalZoom = cam.orthographicSize;
        targetZoom = normalZoom;
    }

    private void Update()
    {
        bool wantsZoom = Input.GetKey(KeyCode.F);

        // Only change state when necessary
        if (wantsZoom != isZoomed &&
            Time.time - lastSwitchTime >= debounceTime)
        {
            isZoomed = wantsZoom;

            targetZoom = isZoomed
                ? zoomedInSize
                : normalZoom;

            lastSwitchTime = Time.time;
        }

        // Smooth zoom animation
        cam.orthographicSize = Mathf.SmoothDamp(
            cam.orthographicSize,
            targetZoom,
            ref zoomVelocity,
            smoothTime
        );
    }
}
