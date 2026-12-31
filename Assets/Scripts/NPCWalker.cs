using UnityEngine;

public class NPCWalker : MonoBehaviour
{
    public enum Route { RingLoop, Spine, WestStreet, ExitLane, Custom }

    public Route route = Route.RingLoop;
    public Transform[] customPoints;     // only used when route = Custom
    public Vector3 routeOffset;          // use only if you moved the park base
    public float speed = 2.2f;
    public float turnSpeed = 6f;
    public float yawOffset = 0f;         // set to 180 if the minifig walks backwards
    public float bobHeight = 0.12f;
    public float bobSpeed = 9f;
    public float swayDegrees = 4f;
    public float pauseAtEnds = 1.5f;

    Vector3[] pts;
    bool loop;
    int index, dir = 1;
    float waitTimer, walkTime;
    Transform visual;
    Vector3 visualStart;

    void Start()
    {
        BuildRoute();
        if (transform.childCount > 0)
        {
            visual = transform.GetChild(0);
            visualStart = visual.localPosition;
        }
        else Debug.LogWarning(name + ": put the minifig INSIDE an empty parent and attach NPCWalker to the parent.");

        // start at the nearest point on the route
        float best = float.MaxValue;
        for (int i = 0; i < pts.Length; i++)
        {
            float d = (new Vector3(pts[i].x, 0, pts[i].z) - new Vector3(transform.position.x, 0, transform.position.z)).sqrMagnitude;
            if (d < best) { best = d; index = i; }
        }
        transform.position = new Vector3(pts[index].x, transform.position.y, pts[index].z);
        Advance();
    }

    void BuildRoute()
    {
        Vector2[] r;
        switch (route)
        {
            case Route.RingLoop:
                loop = true;
                r = new[] { V(-10,68.8f), V(-32,68.8f), V(-32,88), V(-20,88), V(-20,112), V(20,112),
                            V(20,88), V(32,88), V(32,68.8f), V(10,68.8f), V(10,60), V(-10,60) };
                break;
            case Route.Spine: r = new[] { V(0, 35), V(0, 54) }; break;
            case Route.WestStreet: r = new[] { V(-54.4f, 47), V(-54.4f, 105) }; break;
            case Route.ExitLane: r = new[] { V(54.4f, 64), V(54.4f, -5.2f), V(27, -5.2f) }; break;
            default:
                r = new Vector2[customPoints.Length];
                for (int i = 0; i < r.Length; i++) r[i] = new Vector2(customPoints[i].position.x, customPoints[i].position.z);
                loop = true;
                break;
        }
        pts = new Vector3[r.Length];
        for (int i = 0; i < r.Length; i++) pts[i] = new Vector3(r[i].x, 0, r[i].y) + routeOffset;
    }

    static Vector2 V(float x, float z) { return new Vector2(x, z); }

    void Advance()
    {
        if (loop) { index = (index + 1) % pts.Length; return; }
        index += dir;
        if (index >= pts.Length || index < 0) { dir = -dir; index += 2 * dir; }
        waitTimer = pauseAtEnds;
    }

    void Update()
    {
        if (waitTimer > 0f) { waitTimer -= Time.deltaTime; return; }

        Vector3 pos = transform.position;
        Vector3 target = new Vector3(pts[index].x, pos.y, pts[index].z);
        Vector3 to = target - pos;
        float dist = to.magnitude;

        if (dist < 0.15f) { Advance(); return; }

        Vector3 d = to / dist;
        transform.position = pos + d * Mathf.Min(speed * Time.deltaTime, dist);

        Quaternion look = Quaternion.LookRotation(d) * Quaternion.Euler(0, yawOffset, 0);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));

        walkTime += Time.deltaTime * bobSpeed;
        if (visual != null)
        {
            visual.localPosition = visualStart + Vector3.up * Mathf.Abs(Mathf.Sin(walkTime)) * bobHeight;
            visual.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(walkTime) * swayDegrees);
        }
    }
}