using UnityEngine;

public class BobRocketLauncher : MonoBehaviour
{
    [SerializeField] private GameObject rocketPrefab;
    [SerializeField] private float offset;
    [SerializeField] private Vector3 fireSpeed;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void Fire(Vector3 vector)
    {
        GameObject instant = Instantiate(rocketPrefab);
        instant.transform.eulerAngles = new Vector3(90, vector.y, 0f);
        instant.transform.position = transform.position + transform.forward * offset;
        instant.GetComponent<Rigidbody>().AddForce(transform.forward * fireSpeed.x);
        instant.GetComponent<Rigidbody>().AddForce(transform.up * fireSpeed.y);
    }
}
