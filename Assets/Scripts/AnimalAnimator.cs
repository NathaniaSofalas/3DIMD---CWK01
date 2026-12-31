using UnityEngine;

public class AnimalAnimator : MonoBehaviour
{
    public enum Style { Idle, Wander, Waddle, Hop }

    public Style style = Style.Idle;
    public float wanderRadius = 1.2f;   // how far from its start spot it may walk (metres)
    public float moveSpeed = 0.5f;      // metres per second
    public float turnSpeed = 3f;
    public float faceYawOffset = 180f;  // my models face -Z, so 180 makes them face where they walk
    public float breatheAmount = 0.015f;
    public float swayDegrees = 2.5f;
    public float hopHeight = 0.35f;

    Vector3 startPos, startScale, target;
    float yaw, startYaw, phase, waitTimer;
    bool moving;

    void Start()
    {
        startPos = transform.localPosition;
        startScale = transform.localScale;
        startYaw = yaw = transform.localEulerAngles.y;
        phase = Random.Range(0f, 10f);
        target = startPos;
        waitTimer = Random.Range(0.5f, 3f);
    }

    void Update()
    {
        float t = Time.time + phase;

        // 1. Breathing: stretch slightly up and down
        float b = Mathf.Sin(t * 1.4f) * breatheAmount;
        transform.localScale = new Vector3(startScale.x * (1 - b * 0.5f),
                                           startScale.y * (1 + b),
                                           startScale.z * (1 - b * 0.5f));

        Vector3 pos = transform.localPosition;
        float bob = 0f;
        float wiggle = 0f;

        if (style == Style.Idle)
        {
            // slowly look left and right
            yaw = startYaw + Mathf.Sin(t * 0.4f) * 10f;
        }
        else
        {
            if (!moving)
            {
                waitTimer -= Time.deltaTime;
                if (waitTimer <= 0f)
                {
                    Vector2 r = Random.insideUnitCircle * wanderRadius;
                    target = new Vector3(startPos.x + r.x, startPos.y, startPos.z + r.y);
                    moving = true;
                }
            }
            else
            {
                Vector3 to = target - new Vector3(pos.x, startPos.y, pos.z);
                float dist = to.magnitude;
                if (dist < 0.05f)
                {
                    moving = false;
                    waitTimer = Random.Range(1f, 4f);
                }
                else
                {
                    Vector3 dir = to / dist;
                    pos += dir * Mathf.Min(moveSpeed * Time.deltaTime, dist);

                    float desired = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + faceYawOffset;
                    yaw = Mathf.LerpAngle(yaw, desired, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));

                    if (style == Style.Waddle) { wiggle = Mathf.Sin(t * 8f) * 12f; bob = Mathf.Abs(Mathf.Sin(t * 8f)) * 0.06f; }
                    if (style == Style.Hop) { bob = Mathf.Abs(Mathf.Sin(t * 5f)) * hopHeight; }
                    if (style == Style.Wander) { bob = Mathf.Abs(Mathf.Sin(t * 3f)) * 0.03f; }
                }
            }
        }

        pos.y = startPos.y + bob;
        transform.localPosition = pos;
        float roll = Mathf.Sin(t * 0.9f) * swayDegrees;
        transform.localRotation = Quaternion.Euler(0f, yaw + wiggle, roll);
    }
}