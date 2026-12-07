using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;

public class SwarmMetrics : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BoidSettings settings;
    [SerializeField] private TMP_Text metricsText;

    [Header("Update")]
    [SerializeField] private float updateInterval = 0.25f;

    [Header("Current Metrics")]
    [SerializeField] private int boidCount;
    [SerializeField] private float velocityAlignment;
    [SerializeField] private float averagePairDistance;
    [SerializeField] private float averageNearestNeighborDistance;
    [SerializeField] private float averageNeighborCount;
    [SerializeField] private float swarmSpread;

    public int BoidCount => boidCount;
    public float VelocityAlignment => velocityAlignment;
    public float AveragePairDistance => averagePairDistance;
    public float AverageNearestNeighborDistance => averageNearestNeighborDistance;
    public float AverageNeighborCount => averageNeighborCount;
    public float SwarmSpread => swarmSpread;

    private readonly List<Boid> boids = new List<Boid>();
    private float timer;

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer < updateInterval) return;

        timer = 0f;
        CalculateMetrics();
        UpdateText();
    }

    public void CalculateMetrics()
    {
        CollectBoids();

        boidCount = boids.Count;

        if (boidCount == 0)
        {
            velocityAlignment = 0f;
            averagePairDistance = 0f;
            averageNearestNeighborDistance = 0f;
            averageNeighborCount = 0f;
            swarmSpread = 0f;
            return;
        }

        CalculateVelocityAlignment();
        CalculateDistancesAndNeighbors();
        CalculateSpread();
    }

    private void CollectBoids()
    {
        boids.Clear();

#if UNITY_2023_1_OR_NEWER
        Boid[] foundBoids = Object.FindObjectsByType<Boid>(FindObjectsSortMode.None);
#else
        Boid[] foundBoids = Object.FindObjectsOfType<Boid>();
#endif

        for (int i = 0; i < foundBoids.Length; i++)
        {
            if (foundBoids[i] != null && foundBoids[i].isActiveAndEnabled)
                boids.Add(foundBoids[i]);
        }
    }

    private void CalculateVelocityAlignment()
    {
        Vector3 sumDirection = Vector3.zero;
        int movingCount = 0;

        for (int i = 0; i < boids.Count; i++)
        {
            Vector3 v = boids[i].velocity;
            if (v.sqrMagnitude < 0.0001f) continue;

            sumDirection += v.normalized;
            movingCount++;
        }

        if (movingCount == 0)
        {
            velocityAlignment = 0f;
            return;
        }

        velocityAlignment = Mathf.Clamp01(sumDirection.magnitude / movingCount);
    }

    private void CalculateDistancesAndNeighbors()
    {
        if (boidCount < 2)
        {
            averagePairDistance = 0f;
            averageNearestNeighborDistance = 0f;
            averageNeighborCount = 0f;
            return;
        }

        float totalPairDistance = 0f;
        int pairCount = 0;

        float totalNearestDistance = 0f;
        float totalNeighborCount = 0f;

        float neighborRadius = settings != null ? settings.neighborRadius : 10f;
        float neighborRadiusSqr = neighborRadius * neighborRadius;

        for (int i = 0; i < boidCount; i++)
        {
            Vector3 posA = boids[i].transform.position;
            float nearestSqr = float.MaxValue;
            int localNeighborCount = 0;

            for (int j = 0; j < boidCount; j++)
            {
                if (i == j) continue;

                Vector3 posB = boids[j].transform.position;
                float distSqr = (posB - posA).sqrMagnitude;

                if (distSqr < nearestSqr)
                    nearestSqr = distSqr;

                if (distSqr <= neighborRadiusSqr)
                    localNeighborCount++;

                if (j > i)
                {
                    totalPairDistance += Mathf.Sqrt(distSqr);
                    pairCount++;
                }
            }

            if (nearestSqr < float.MaxValue)
                totalNearestDistance += Mathf.Sqrt(nearestSqr);

            totalNeighborCount += localNeighborCount;
        }

        averagePairDistance = pairCount > 0 ? totalPairDistance / pairCount : 0f;
        averageNearestNeighborDistance = totalNearestDistance / boidCount;
        averageNeighborCount = totalNeighborCount / boidCount;
    }

    private void CalculateSpread()
    {
        Vector3 center = Vector3.zero;

        for (int i = 0; i < boids.Count; i++)
            center += boids[i].transform.position;

        center /= boidCount;

        float totalDistanceToCenter = 0f;

        for (int i = 0; i < boids.Count; i++)
            totalDistanceToCenter += Vector3.Distance(boids[i].transform.position, center);

        swarmSpread = totalDistanceToCenter / boidCount;
    }

    private void UpdateText()
    {
        if (metricsText == null) return;

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("Metrics");
        sb.AppendLine($"Boids: {boidCount}");
        sb.AppendLine($"Alignment: {velocityAlignment:F3}");
        sb.AppendLine($"Pair dist.: {averagePairDistance:F2}");
        sb.AppendLine($"Nearest dist.: {averageNearestNeighborDistance:F2}");
        sb.AppendLine($"Neighbours: {averageNeighborCount:F2}");
        sb.AppendLine($"Spread: {swarmSpread:F2}");

        metricsText.text = sb.ToString();
    }

    public string GetCurrentMetricsLine(string separator = "\t")
    {
        CultureInfo ci = CultureInfo.InvariantCulture;

        return string.Join(separator,
            boidCount.ToString(ci),
            velocityAlignment.ToString("F6", ci),
            averagePairDistance.ToString("F6", ci),
            averageNearestNeighborDistance.ToString("F6", ci),
            averageNeighborCount.ToString("F6", ci),
            swarmSpread.ToString("F6", ci)
        );
    }
}
