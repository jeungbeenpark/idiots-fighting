using UnityEngine;

[RequireComponent(typeof(Canvas))]
public class WorldCanvasFitter : MonoBehaviour
{
    [SerializeField] Camera cam;
    [SerializeField] Vector2 referenceSize = new Vector2(1920, 1080);
    [Range(0f, 1f)] [SerializeField] float matchWidthOrHeight = 0.5f;  // 0 = width, 1 = height
    [SerializeField] float distance = 10f;          // distance in front of the camera
    [SerializeField] bool followCamera = true;      // keep position/rotation in front of the camera

    RectTransform rt;
    int lastW, lastH;
    float lastSize, lastAspect;

    void Awake()
    {
        rt = (RectTransform)transform;
        if (cam == null) cam = Camera.main;
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = cam;                    // makes sure clicks use the right camera
    }

    void LateUpdate()
    {
        if (cam == null) return;

        float size = cam.orthographic ? cam.orthographicSize : cam.fieldOfView;
        if (Screen.width != lastW || Screen.height != lastH ||
            !Mathf.Approximately(size, lastSize) ||
            !Mathf.Approximately(cam.aspect, lastAspect))
        {
            lastW = Screen.width; lastH = Screen.height;
            lastSize = size; lastAspect = cam.aspect;
            Fit();
        }

        if (followCamera)
        {
            transform.position = cam.transform.position + cam.transform.forward * distance;
            transform.rotation = cam.transform.rotation;
        }
    }

    void Fit()
    {
        // visible world size at the canvas distance
        float worldH = cam.orthographic
            ? 2f * cam.orthographicSize
            : 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float worldW = worldH * cam.aspect;

        // scale like a Canvas Scaler: blend between matching width and height
        float scaleW = worldW / referenceSize.x;
        float scaleH = worldH / referenceSize.y;
        float scale = Mathf.Lerp(scaleW, scaleH, matchWidthOrHeight);

        rt.localScale = Vector3.one * scale;
        rt.sizeDelta = new Vector2(worldW / scale, worldH / scale);   // canvas rect matches the screen aspect
    }
}