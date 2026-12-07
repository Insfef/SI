using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class BorderRenderer : MonoBehaviour
{
    public BoidManager manager;

    private LineRenderer lineRenderer;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.useWorldSpace = true;
        lineRenderer.loop = false;
    }

    private void LateUpdate()
    {
        if (manager == null)
            return;

        if (manager.Is3D)
            DrawBox();
        else
            DrawRectangle();
    }

    private void DrawRectangle()
    {
        Vector3 center = manager.transform.position;
        float halfX = manager.spawnArea.x * 0.5f + 0.5f;
        float halfY = manager.spawnArea.y * 0.5f + 0.5f;

        lineRenderer.positionCount = 5;
        lineRenderer.loop = false;

        lineRenderer.SetPosition(0, new Vector3(center.x - halfX, center.y - halfY, center.z));
        lineRenderer.SetPosition(1, new Vector3(center.x - halfX, center.y + halfY, center.z));
        lineRenderer.SetPosition(2, new Vector3(center.x + halfX, center.y + halfY, center.z));
        lineRenderer.SetPosition(3, new Vector3(center.x + halfX, center.y - halfY, center.z));
        lineRenderer.SetPosition(4, new Vector3(center.x - halfX, center.y - halfY, center.z));
    }

    private void DrawBox()
    {
        Vector3 c = manager.transform.position;
        float hx = manager.spawnArea.x * 0.5f + 0.5f;
        float hy = manager.spawnArea.y * 0.5f + 0.5f;
        float hz = manager.spawnArea.z * 0.5f + 0.5f;

        Vector3 p000 = c + new Vector3(-hx, -hy, -hz);
        Vector3 p001 = c + new Vector3(-hx, -hy, hz);
        Vector3 p010 = c + new Vector3(-hx, hy, -hz);
        Vector3 p011 = c + new Vector3(-hx, hy, hz);
        Vector3 p100 = c + new Vector3(hx, -hy, -hz);
        Vector3 p101 = c + new Vector3(hx, -hy, hz);
        Vector3 p110 = c + new Vector3(hx, hy, -hz);
        Vector3 p111 = c + new Vector3(hx, hy, hz);

        Vector3[] points =
        {
            p000, p100, p110, p010, p000,
            p001, p101, p111, p011, p001,
            p101, p100, p110, p111, p011, p010
        };

        lineRenderer.positionCount = points.Length;
        lineRenderer.loop = false;

        for (int i = 0; i < points.Length; i++)
            lineRenderer.SetPosition(i, points[i]);
    }
}
