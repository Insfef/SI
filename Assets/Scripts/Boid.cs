using UnityEngine;

public class Boid : MonoBehaviour
{
    [HideInInspector]
    public Vector3 velocity;

    [Header("Visual orientation")]
    [Tooltip("Additional correction for the visual model. Leave zero if the 3D mode looks correct.")]
    public Vector3 rotationOffsetEuler = Vector3.zero;

    [Tooltip("Use this only if the boid appears mirrored or its visible side is turned away in 2D mode.")]
    public bool flip2DVisualSide = false;

    public void UpdateBoidPosition(float deltaTime, BoidSettings settings, Vector3 acceleration, bool use3D)
    {
        if (!use3D)
        {
            acceleration.z = 0f;
            velocity.z = 0f;
        }

        velocity += acceleration * deltaTime;

        float speed = velocity.magnitude;
        if (speed > settings.maxSpeed)
        {
            velocity = velocity / speed * settings.maxSpeed;
        }
        else if (speed < settings.minSpeed)
        {
            if (speed < 0.001f)
            {
                Vector3 randomDirection;

                if (use3D)
                {
                    randomDirection = Random.onUnitSphere;
                }
                else
                {
                    Vector2 direction2D = Random.insideUnitCircle.normalized;
                    randomDirection = new Vector3(direction2D.x, direction2D.y, 0f);
                }

                if (randomDirection.sqrMagnitude < 0.0001f)
                    randomDirection = use3D ? Vector3.forward : Vector3.right;

                velocity = randomDirection.normalized * settings.minSpeed;
            }
            else
            {
                velocity = velocity / speed * settings.minSpeed;
            }
        }

        if (!use3D)
            velocity.z = 0f;

        transform.position += velocity * deltaTime;

        if (!use3D)
        {
            Vector3 position = transform.position;
            position.z = 0f;
            transform.position = position;
        }

        UpdateVisualRotation(use3D);
    }

    private void UpdateVisualRotation(bool use3D)
    {
        if (velocity.sqrMagnitude < 0.0001f)
            return;

        Quaternion offset = Quaternion.Euler(rotationOffsetEuler);

        if (use3D)
        {
            Quaternion lookRotation = Quaternion.LookRotation(velocity.normalized, Vector3.up);
            transform.rotation = lookRotation * offset;
        }
        else
        {
            Vector3 direction2D = new Vector3(velocity.x, velocity.y, 0f);
            if (direction2D.sqrMagnitude < 0.0001f)
                return;

            direction2D.Normalize();

            Vector3 visualUp = flip2DVisualSide ? Vector3.forward : Vector3.back;
            Quaternion lookRotation = Quaternion.LookRotation(direction2D, visualUp);
            transform.rotation = lookRotation * offset;
        }
    }
}
