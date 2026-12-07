using UnityEngine;

[CreateAssetMenu(menuName = "Swarm/Boid Settings")]
public class BoidSettings : ScriptableObject
{
    [Header("Neighbourhood")]
    [Range(0.5f, 20f)]
    public float neighborRadius = 5f;

    [Range(0.1f, 10f)]
    public float separationRadius = 2f;

    [Header("Dynamics")]
    [Range(0.1f, 20f)]
    public float maxSpeed = 5f;

    [HideInInspector]
    public float minSpeed;

    [Range(0.01f, 50f)]
    public float maxForce = 10f;

    [Header("Rule Weights")]
    [Range(0f, 3f)]
    public float separationWeight = 1.5f;

    [Range(0f, 3f)]
    public float alignmentWeight = 1.0f;

    [Range(0f, 3f)]
    public float cohesionWeight = 1.0f;

    [Header("Noise")]
    [Tooltip("Random acceleration added to the boid. Set to 0 for deterministic experiments.")]
    [Range(0f, 2f)]
    public float noiseStrength = 0.0f;

    private void OnValidate()
    {
        maxSpeed = Mathf.Max(0.01f, maxSpeed);
        maxForce = Mathf.Max(0.01f, maxForce);
        separationRadius = Mathf.Min(separationRadius, neighborRadius);

        minSpeed = maxSpeed * 0.4f;
    }
}
