using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class CameraOrbit : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Orbit")]
    [SerializeField] private float distance = 150f;
    [SerializeField] private float minDistance = 30f;
    [SerializeField] private float maxDistance = 240f;
    [SerializeField] private float rotationSpeed = 0.25f;
    [SerializeField] private float zoomSpeed = 30f;

    [Header("Screen Framing")]
    [Tooltip("Positive value moves the simulation visually to the left side of the screen.")]
    [SerializeField] private float horizontalOffset = 18f;

    [Tooltip("Positive value moves the simulation visually lower on the screen.")]
    [SerializeField] private float verticalOffset = 0f;

    [Header("Angles")]
    [SerializeField] private float yaw = 0f;
    [SerializeField] private float pitch = 25f;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 80f;

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        ApplyCameraPosition();
    }

    private void Start()
    {
        if (target == null)
        {
            GameObject center = new GameObject("CameraOrbitTarget");
            center.transform.position = Vector3.zero;
            target = center.transform;
        }

        ApplyCameraPosition();
    }

    private void LateUpdate()
    {
        if (Mouse.current == null)
            return;

        bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        if (!pointerOverUi && Mouse.current.rightButton.isPressed)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            yaw += delta.x * rotationSpeed;
            pitch -= delta.y * rotationSpeed;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        if (!pointerOverUi)
        {
            Vector2 scroll = Mouse.current.scroll.ReadValue();
            if (Mathf.Abs(scroll.y) > 0.01f)
            {
                distance -= scroll.y * zoomSpeed * Time.deltaTime;
                distance = Mathf.Clamp(distance, minDistance, maxDistance);
            }
        }

        ApplyCameraPosition();
    }

    private void ApplyCameraPosition()
    {
        if (target == null)
            return;

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);

        Vector3 cameraDirection = rotation * Vector3.back;
        Vector3 cameraRight = rotation * Vector3.right;
        Vector3 cameraUp = rotation * Vector3.up;

        Vector3 lookPoint = target.position + cameraRight * horizontalOffset + cameraUp * verticalOffset;

        transform.position = lookPoint + cameraDirection * distance;
        transform.LookAt(lookPoint);
    }
}
