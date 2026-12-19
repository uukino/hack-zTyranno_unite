using UnityEngine;

public class BobCameraController : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset;
    [SerializeField, Min(0f)] private float bossThirdPersonDistance = 7.5f;
    [SerializeField, Min(0f)] private float bossThirdPersonHeight = 4.8f;
    [SerializeField, Min(0f)] private float bossThirdPersonSideOffset = 3f;
    [SerializeField, Min(0f)] private float bossCameraFollowSharpness = 5f;
    private Transform bossTarget;
    private Quaternion defaultRotation;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        defaultRotation = transform.rotation;
    }

    // Update is called once per frame
    void Update()
    {
        if (target == null) return;
        if (bossTarget == null)
        {
            transform.position = target.position + offset;
            transform.rotation = defaultRotation;
            return;
        }

        Vector3 playerCenter = target.position + Vector3.up * 1.1f;
        Vector3 bossCenter = bossTarget.position + Vector3.up * 2.5f;
        Vector3 towardBoss = bossCenter - playerCenter;
        towardBoss.y = 0f;
        float separation = towardBoss.magnitude;
        if (separation < 0.01f) towardBoss = target.forward;
        towardBoss.y = 0f;
        towardBoss.Normalize();

        Vector3 side = Vector3.Cross(Vector3.up, towardBoss).normalized;
        Vector3 midpoint = (playerCenter + bossCenter) * 0.5f;
        Vector3 lookPoint = Vector3.Lerp(playerCenter, bossCenter, 0.58f);
        float followDistance = bossThirdPersonDistance + separation * 0.85f;
        float cameraHeight = bossThirdPersonHeight + separation * 0.25f;
        float sideOffset = bossThirdPersonSideOffset + separation * 0.12f;
        Vector3 desiredPosition = midpoint - towardBoss * followDistance + side * sideOffset + Vector3.up * cameraHeight;
        Quaternion desiredRotation = Quaternion.LookRotation(lookPoint - desiredPosition, Vector3.up);

        float blend = 1f - Mathf.Exp(-bossCameraFollowSharpness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, blend);
    }

    public void SetBossTarget(Transform boss)
    {
        bossTarget = boss;
    }
}
