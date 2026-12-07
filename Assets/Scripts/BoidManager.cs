using System.Collections.Generic;
using UnityEngine;

public class BoidManager : MonoBehaviour
{
    public enum SimulationMode
    {
        Mode2D = 0,
        Mode3D = 1
    }

    [Header("References")]
    public BoidSettings settings;
    public Boid boidPrefab;

    [Header("Simulation Mode")]
    public SimulationMode simulationMode = SimulationMode.Mode3D;

    [Header("Spawn")]
    public Vector3 spawnArea = new Vector3(80f, 50f, 80f);

    [Tooltip("Desired number of boids")]
    public int boidCount = 100;

    [Header("Boundary")]
    [Tooltip("Adds a smooth steering force toward the center as agents approach the boundary.")]
    public bool useBoundarySteering = true;

    [Range(0.1f, 0.95f)]
    [Tooltip("Normalized distance from center where boundary steering begins. 0.6 means it starts after 60% of the half-size.")]
    public float boundaryStart = 0.6f;

    [Range(0.1f, 10f)]
    [Tooltip("Strength of the smooth return-to-center steering.")]
    public float boundaryStrength = 2.0f;

    [Tooltip("Emergency protection: keeps agents inside the working area if they still cross the boundary.")]
    public bool keepInsideHardBoundary = true;

    [Header("Debug")]
    public bool drawSpawnArea = true;

    private readonly List<Boid> boids = new List<Boid>();

    public bool Is3D => simulationMode == SimulationMode.Mode3D;

    private void Start()
    {
        SetBoidCount(boidCount);
    }

    public IReadOnlyList<Boid> GetBoids()
    {
        return boids;
    }

    public void SetSimulationMode(int modeIndex)
    {
        SimulationMode newMode = modeIndex == 0 ? SimulationMode.Mode2D : SimulationMode.Mode3D;
        SetSimulationMode(newMode);
    }

    public void SetSimulationMode(SimulationMode newMode)
    {
        if (simulationMode == newMode)
            return;

        simulationMode = newMode;
        ResetBoids();
    }

    public void SetBoidCount(float newCount)
    {
        SetBoidCount(Mathf.RoundToInt(newCount));
    }

    public void SetBoidCount(int newCount)
    {
        if (newCount < 0) newCount = 0;
        boidCount = newCount;

        int current = boids.Count;
        int diff = newCount - current;

        if (diff > 0)
        {
            if (settings == null || boidPrefab == null)
            {
                Debug.LogError("BoidManager: assign Settings and Boid Prefab before creating agents.");
                return;
            }

            AddBoids(diff);
        }
        else if (diff < 0)
            RemoveBoids(-diff);
    }

    private void AddBoids(int countToAdd)
    {
        float halfX = spawnArea.x * 0.5f;
        float halfY = spawnArea.y * 0.5f;
        float halfZ = Is3D ? spawnArea.z * 0.5f : 0f;

        float spawnFactor = 0.55f;

        for (int i = 0; i < countToAdd; i++)
        {
            Vector3 pos = transform.position + new Vector3(
                Random.Range(-halfX * spawnFactor, halfX * spawnFactor),
                Random.Range(-halfY * spawnFactor, halfY * spawnFactor),
                Is3D ? Random.Range(-halfZ * spawnFactor, halfZ * spawnFactor) : 0f
            );

            Boid boid = Instantiate(boidPrefab, pos, Quaternion.identity);

            Vector3 direction;
            if (Is3D)
            {
                direction = Random.onUnitSphere;
            }
            else
            {
                Vector2 direction2D = Random.insideUnitCircle.normalized;
                direction = new Vector3(direction2D.x, direction2D.y, 0f);
            }

            if (direction.sqrMagnitude < 0.0001f)
                direction = Is3D ? Vector3.forward : Vector3.right;

            boid.velocity = direction.normalized * settings.maxSpeed * 0.5f;
            boids.Add(boid);
        }
    }

    private void RemoveBoids(int countToRemove)
    {
        for (int i = 0; i < countToRemove; i++)
        {
            if (boids.Count == 0) break;

            int lastIndex = boids.Count - 1;
            Boid boid = boids[lastIndex];
            if (boid != null)
                Destroy(boid.gameObject);

            boids.RemoveAt(lastIndex);
        }
    }

    public void ResetBoids()
    {
        for (int i = 0; i < boids.Count; i++)
        {
            if (boids[i] != null)
                Destroy(boids[i].gameObject);
        }

        boids.Clear();
        SetBoidCount(boidCount);
    }

    private void Update()
    {
        if (boids.Count == 0 || settings == null)
            return;

        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f)
            return;

        for (int i = 0; i < boids.Count; i++)
        {
            Boid boid = boids[i];
            if (boid == null) continue;

            Vector3 acceleration = ComputeBoidAcceleration(boid);

            if (useBoundarySteering)
                acceleration += ComputeSmoothBoundarySteering(boid);

            if (!Is3D)
                acceleration.z = 0f;

            acceleration = Vector3.ClampMagnitude(acceleration, settings.maxForce);
            boid.UpdateBoidPosition(deltaTime, settings, acceleration, Is3D);

            if (keepInsideHardBoundary)
                KeepInsideBounds(boid);
        }
    }

    private Vector3 ComputeBoidAcceleration(Boid boid)
    {
        Vector3 boidPos = boid.transform.position;
        Vector3 boidVel = boid.velocity;

        if (!Is3D)
        {
            boidPos.z = 0f;
            boidVel.z = 0f;
        }

        Vector3 separation = Vector3.zero;
        Vector3 alignment = Vector3.zero;
        Vector3 cohesion = Vector3.zero;
        int neighborCount = 0;

        float neighborRadiusSqr = settings.neighborRadius * settings.neighborRadius;
        float separationRadiusSqr = settings.separationRadius * settings.separationRadius;

        for (int i = 0; i < boids.Count; i++)
        {
            Boid other = boids[i];
            if (other == null || other == boid) continue;

            Vector3 otherPos = other.transform.position;
            if (!Is3D)
                otherPos.z = 0f;

            Vector3 offset = otherPos - boidPos;
            float distSqr = offset.sqrMagnitude;

            if (distSqr <= neighborRadiusSqr)
            {
                neighborCount++;
                cohesion += otherPos;

                Vector3 otherVelocity = other.velocity;
                if (!Is3D)
                    otherVelocity.z = 0f;
                alignment += otherVelocity;

                if (distSqr < separationRadiusSqr && distSqr > 0.0001f)
                {
                    float dist = Mathf.Sqrt(distSqr);
                    separation += -offset / (dist * dist);
                }
            }
        }

        Vector3 acceleration = Vector3.zero;

        if (neighborCount > 0)
        {
            cohesion /= neighborCount;
            alignment /= neighborCount;

            Vector3 cohesionSteer = SteerTowards(cohesion - boidPos, boidVel);
            Vector3 alignmentSteer = SteerTowards(alignment, boidVel);
            Vector3 separationSteer = SteerTowards(separation, boidVel);

            acceleration += cohesionSteer * settings.cohesionWeight;
            acceleration += alignmentSteer * settings.alignmentWeight;
            acceleration += separationSteer * settings.separationWeight;
        }

        if (settings.noiseStrength > 0f)
        {
            if (Is3D)
            {
                acceleration += Random.onUnitSphere * settings.noiseStrength;
            }
            else
            {
                Vector2 noise2D = Random.insideUnitCircle.normalized * settings.noiseStrength;
                acceleration += new Vector3(noise2D.x, noise2D.y, 0f);
            }
        }

        if (!Is3D)
            acceleration.z = 0f;

        return acceleration;
    }

    private Vector3 ComputeSmoothBoundarySteering(Boid boid)
    {
        Vector3 center = transform.position;
        Vector3 local = boid.transform.position - center;

        if (!Is3D)
            local.z = 0f;

        float halfX = Mathf.Max(spawnArea.x * 0.5f, 0.001f);
        float halfY = Mathf.Max(spawnArea.y * 0.5f, 0.001f);
        float halfZ = Mathf.Max(spawnArea.z * 0.5f, 0.001f);

        float nx = Mathf.Abs(local.x) / halfX;
        float ny = Mathf.Abs(local.y) / halfY;
        float nz = Is3D ? Mathf.Abs(local.z) / halfZ : 0f;
        float edgeFactor = Mathf.Max(nx, Mathf.Max(ny, nz));

        if (edgeFactor <= boundaryStart)
            return Vector3.zero;

        float t = Mathf.InverseLerp(boundaryStart, 1f, edgeFactor);
        float smooth = t * t * (3f - 2f * t);

        Vector3 desiredDirection = (center - boid.transform.position);
        if (!Is3D)
            desiredDirection.z = 0f;

        if (desiredDirection.sqrMagnitude < 0.0001f)
            return Vector3.zero;

        Vector3 desiredVelocity = desiredDirection.normalized * settings.maxSpeed;
        Vector3 steer = desiredVelocity - boid.velocity;

        if (!Is3D)
            steer.z = 0f;

        steer = Vector3.ClampMagnitude(steer, settings.maxForce);
        return steer * boundaryStrength * smooth;
    }

    private void KeepInsideBounds(Boid boid)
    {
        Vector3 center = transform.position;
        Vector3 local = boid.transform.position - center;

        float halfX = spawnArea.x * 0.5f;
        float halfY = spawnArea.y * 0.5f;
        float halfZ = spawnArea.z * 0.5f;

        bool corrected = false;
        Vector3 inward = Vector3.zero;

        if (local.x > halfX)
        {
            local.x = halfX;
            inward += Vector3.left;
            corrected = true;
        }
        else if (local.x < -halfX)
        {
            local.x = -halfX;
            inward += Vector3.right;
            corrected = true;
        }

        if (local.y > halfY)
        {
            local.y = halfY;
            inward += Vector3.down;
            corrected = true;
        }
        else if (local.y < -halfY)
        {
            local.y = -halfY;
            inward += Vector3.up;
            corrected = true;
        }

        if (Is3D)
        {
            if (local.z > halfZ)
            {
                local.z = halfZ;
                inward += Vector3.back;
                corrected = true;
            }
            else if (local.z < -halfZ)
            {
                local.z = -halfZ;
                inward += Vector3.forward;
                corrected = true;
            }
        }
        else
        {
            local.z = 0f;
        }

        if (!corrected && Is3D)
            return;

        boid.transform.position = center + local;

        if (corrected && inward.sqrMagnitude > 0.0001f)
        {
            float speed = Mathf.Clamp(boid.velocity.magnitude, settings.minSpeed, settings.maxSpeed);
            Vector3 inwardVelocity = inward.normalized * speed;
            if (!Is3D)
                inwardVelocity.z = 0f;
            boid.velocity = Vector3.Lerp(boid.velocity, inwardVelocity, 0.6f);
        }
    }

    private Vector3 SteerTowards(Vector3 desired, Vector3 currentVelocity)
    {
        if (!Is3D)
        {
            desired.z = 0f;
            currentVelocity.z = 0f;
        }

        if (desired.sqrMagnitude < 0.0001f)
            return Vector3.zero;

        desired = desired.normalized * settings.maxSpeed;
        Vector3 steer = desired - currentVelocity;

        if (!Is3D)
            steer.z = 0f;

        return Vector3.ClampMagnitude(steer, settings.maxForce);
    }
}
