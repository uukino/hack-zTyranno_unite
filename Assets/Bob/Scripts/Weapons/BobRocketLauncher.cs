using UnityEngine;
using Cysharp.Threading.Tasks;

public class BobRocketLauncher : MonoBehaviour
{
    [SerializeField] private GameObject rocketPrefab;
    [SerializeField] private float offset;
    [SerializeField] private Vector3 fireSpeed;
    [SerializeField] private float delay = 0.2f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    async public void Fire(Vector3 vector)
    {
        await UniTask.Delay((int)(delay * 1000));
        GameObject instant = Instantiate(rocketPrefab);
        instant.transform.eulerAngles = new Vector3(90, vector.y, 0f);
        instant.transform.position = transform.position + transform.forward * offset;
        instant.GetComponent<Rigidbody>().AddForce(transform.forward * fireSpeed.x);
        instant.GetComponent<Rigidbody>().AddForce(transform.up * fireSpeed.y);
    }
}
