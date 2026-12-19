using System.Collections;
using UnityEngine;

public class BobRocket : MonoBehaviour
{
    [SerializeField] private GameObject rocket;
    [SerializeField] private GameObject collision;
    [SerializeField] private GameObject effect;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void OnCollisionStay(Collision collision)
    {
        StartCoroutine(Explotion());
    }
    private IEnumerator Explotion()
    {
        GetComponent<Rigidbody>().isKinematic = true;
        rocket.SetActive(false);
        collision.SetActive(true);
        effect.SetActive(true);
        effect.transform.eulerAngles = new Vector3(0, 0, 0);
        yield return new WaitForSeconds(0.2f);
        collision.SetActive(false);
        yield return new WaitForSeconds(1f);
        Destroy(gameObject);
    }
}
