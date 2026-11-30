using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

[System.Serializable]
public class Artefact
{
    public string title;
    [TextArea(3, 8)] public string description;
    public GameObject model;
    public AudioClip narration;
}

// AR museum viewer.
//  1. Scanning: the phone looks for flat surfaces (dotted planes).
//  2. Tap a surface: the artefact is placed standing on it. Walk around it; LOD switches with distance.
//  3. "Hold in hand": the artefact follows the camera like an object held in your hand.
//  Next / Previous switch artefacts in the same spot and update the title, text and narration.
//  One finger drag rotates, pinch scales (placed) or moves nearer/farther (held).
public class ArtefactViewer : MonoBehaviour
{
    public Artefact[] artefacts;
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public TMP_Text hintText;
    public TMP_Text holdButtonLabel;
    public AudioSource audioSource;
    public Transform holdPoint;
    public ARRaycastManager raycastManager;
    public ARPlaneManager planeManager;

    public float rotateSpeed = 0.3f;
    public float minDistance = 0.3f, maxDistance = 3f;
    public float minScale = 0.5f, maxScale = 4f;

    enum Mode { Scanning, Placed, Held }
    Mode mode = Mode.Scanning;

    int current;
    Quaternion[] startRotations;
    Transform cameraTransform;
    Vector3 holdLocalPosition;
    Quaternion holdLocalRotation;
    Vector3 groundPoint;                 // where the artefact stands when placed
    readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();

    // tap detection
    Vector2 touchStart;
    float touchStartTime;
    bool touchMoved, touchOnUI;

    void OnEnable()  { EnhancedTouchSupport.Enable(); }
    void OnDisable() { EnhancedTouchSupport.Disable(); }

    void Start()
    {
        startRotations = new Quaternion[artefacts.Length];
        for (int i = 0; i < artefacts.Length; i++)
            startRotations[i] = artefacts[i].model.transform.localRotation;

        cameraTransform = holdPoint.parent;
        // Draw objects right up to the lens (default 10 cm cuts the held artefact open when zoomed in)
        Camera cam = cameraTransform.GetComponent<Camera>();
        if (cam != null) cam.nearClipPlane = 0.01f;
        holdLocalPosition = holdPoint.localPosition;
        holdLocalRotation = holdPoint.localRotation;

        holdPoint.SetParent(null, true);
        SetMode(Mode.Scanning);
        Show(0);
    }

    // ---------------- buttons ----------------
    // Switching artefacts starts again from surface scanning: the new artefact is placed with a tap
    public void Next()     { Rescan(); Show((current + 1) % artefacts.Length); }
    public void Previous() { Rescan(); Show((current - 1 + artefacts.Length) % artefacts.Length); }

    void Rescan()
    {
        if (audioSource) audioSource.Stop();
        holdPoint.SetParent(null, true);
        holdPoint.localScale = Vector3.one;
        SetMode(Mode.Scanning);
    }

    // "Hold in hand" <-> "Place"
    public void ToggleHold()
    {
        if (mode != Mode.Held)
        {
            holdPoint.SetParent(cameraTransform, false);
            holdPoint.localPosition = holdLocalPosition;
            holdPoint.localRotation = holdLocalRotation;
            holdPoint.localScale = Vector3.one;
            SetMode(Mode.Held);
        }
        else
        {
            // Put it down on the surface in the middle of the screen, or leave it floating if none
            Vector2 centre = new Vector2(Screen.width / 2f, Screen.height / 2f);
            if (RaycastPlane(centre, out Pose pose)) PlaceAt(pose);
            else { holdPoint.SetParent(null, true); SetMode(Mode.Placed); }
        }
    }

    // ---------------- core ----------------
    void Show(int index)
    {
        current = index;
        // Only the selected artefact is active; the other one is not rendered at all
        for (int i = 0; i < artefacts.Length; i++)
            artefacts[i].model.SetActive(i == index && mode != Mode.Scanning);

        Artefact a = artefacts[index];
        a.model.transform.localRotation = startRotations[index];
        a.model.transform.localPosition = Vector3.zero;
        if (mode == Mode.Placed) Ground();

        if (titleText) titleText.text = a.title;
        if (descriptionText) descriptionText.text = a.description;
        if (audioSource && mode != Mode.Scanning) PlayNarration();
    }

    void PlayNarration()
    {
        audioSource.Stop();
        AudioClip clip = artefacts[current].narration;
        if (clip != null) { audioSource.clip = clip; audioSource.Play(); }
    }

    void SetMode(Mode m)
    {
        bool wasScanning = mode == Mode.Scanning;
        mode = m;
        for (int i = 0; i < artefacts.Length; i++)
            artefacts[i].model.SetActive(i == current && mode != Mode.Scanning);
        if (wasScanning && mode != Mode.Scanning && audioSource) PlayNarration();

        if (holdButtonLabel) holdButtonLabel.text = mode == Mode.Held ? "Place" : "Hold in hand";
        if (hintText)
        {
            hintText.text = mode == Mode.Scanning
                ? "Move your phone slowly to find a surface, then tap it to place the artefact"
                : mode == Mode.Placed ? "Walk around it  •  drag to rotate  •  pinch to resize  •  tap to move"
                : "Holding  •  drag to turn it  •  pinch to zoom";
        }
    }

    bool RaycastPlane(Vector2 screenPoint, out Pose pose)
    {
        pose = default;
        if (raycastManager == null || !raycastManager.Raycast(screenPoint, hits, TrackableType.PlaneWithinPolygon))
            return false;
        pose = hits[0].pose;
        return true;
    }

    void PlaceAt(Pose pose)
    {
        holdPoint.SetParent(null, true);
        groundPoint = pose.position;
        // Face the camera, but stay upright
        Vector3 toCamera = Camera.main.transform.position - pose.position;
        toCamera.y = 0f;
        holdPoint.rotation = toCamera.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(-toCamera) : Quaternion.identity;
        holdPoint.position = pose.position;
        SetMode(Mode.Placed);
        Ground();
    }

    // Lift the artefact so its lowest point sits exactly on the surface
    void Ground()
    {
        holdPoint.position = groundPoint;
        Renderer[] rs = artefacts[current].model.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        holdPoint.position += Vector3.up * (groundPoint.y - b.min.y);
    }

    // While the artefact is held, the dotted surfaces are hidden: when the phone points down at a table,
    // the held artefact is often "below" the table surface and the dots would be drawn over it.
    void UpdatePlaneVisibility()
    {
        if (planeManager == null) return;
        bool visible = mode != Mode.Held;
        // Deactivate the whole plane object: ARPlaneMeshVisualizer re-enables the renderer on its own
        foreach (ARPlane plane in planeManager.trackables)
            if (plane.gameObject.activeSelf != visible) plane.gameObject.SetActive(visible);
    }

    void Update()
    {
        if (artefacts == null || artefacts.Length == 0) return;
        UpdatePlaneVisibility();
        var touches = Touch.activeTouches;
        var es = UnityEngine.EventSystems.EventSystem.current;

        if (touches.Count == 1)
        {
            Touch t = touches[0];
            if (t.phase == TouchPhase.Began)
            {
                touchStart = t.screenPosition;
                touchStartTime = Time.time;
                touchMoved = false;
                touchOnUI = es != null && es.IsPointerOverGameObject(t.touchId);
            }
            if (touchOnUI) return;

            if ((t.screenPosition - touchStart).magnitude > 25f) touchMoved = true;

            if (touchMoved && mode != Mode.Scanning)
            {
                // Drag: rotate the artefact
                Transform model = artefacts[current].model.transform;
                Vector2 d = t.delta;
                model.Rotate(Vector3.up, -d.x * rotateSpeed, Space.World);
                if (mode == Mode.Held)
                    model.Rotate(cameraTransform.right, d.y * rotateSpeed, Space.World);
            }

            if (t.phase == TouchPhase.Ended && !touchMoved && Time.time - touchStartTime < 0.5f && mode != Mode.Held)
            {
                // Tap: place on (or move to) the surface that was tapped
                if (RaycastPlane(t.screenPosition, out Pose pose)) PlaceAt(pose);
            }
        }
        else if (touches.Count == 2 && mode != Mode.Scanning)
        {
            Touch t0 = touches[0], t1 = touches[1];
            float before = Vector2.Distance(t0.screenPosition - t0.delta, t1.screenPosition - t1.delta);
            float now = Vector2.Distance(t0.screenPosition, t1.screenPosition);
            if (before < 1f) return;

            if (mode == Mode.Held)
            {
                // Pinch: zoom the held artefact (enlarge/shrink it) at a fixed 50 cm in front of the lens.
                // Even at 4x its front stays ~14 cm away, well beyond the 1 cm near clip plane.
                float s = Mathf.Clamp(holdPoint.localScale.x * (now / before), minScale, maxScale);
                holdPoint.localScale = Vector3.one * s;
                holdPoint.localPosition = holdLocalPosition;
            }
            else
            {
                // Pinch: resize the placed artefact (it stays standing on the surface)
                float s = Mathf.Clamp(holdPoint.localScale.x * (now / before), minScale, maxScale);
                holdPoint.localScale = Vector3.one * s;
                Ground();
            }
        }
    }
}
