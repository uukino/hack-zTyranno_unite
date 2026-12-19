using UnityEngine;
using Cysharp.Threading.Tasks;

public class BobRocketLauncher : MonoBehaviour
{
    [SerializeField] private GameObject rocketPrefab;
    [SerializeField] private float offset;
    [SerializeField] private Vector3 fireSpeed;
    [SerializeField] private float delay = 0.2f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    async public void Fire(Vector3 vector, bool aimUpForBoss = false)
    {
        await UniTask.Delay((int)(delay * 1000));
        GameObject instant = Instantiate(rocketPrefab);
        Vector3 launchDirection = Quaternion.Euler(aimUpForBoss ? -18f : 0f, vector.y, 0f) * Vector3.forward;
        instant.transform.rotation = Quaternion.LookRotation(launchDirection) * Quaternion.Euler(90f, 0f, 0f);
        instant.transform.position = transform.position + launchDirection * offset;
        instant.GetComponent<Rigidbody>().AddForce(launchDirection * fireSpeed.x);
        instant.GetComponent<Rigidbody>().AddForce(transform.up * fireSpeed.y);
    }
}
