using System.Collections;
using UnityEngine;

public class BobRocket : MonoBehaviour
{
    [SerializeField] private GameObject collision;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void OnCollisionStay(Collision collision)
    {
        StartCoroutine(Explotion());
    }
    private IEnumerator Explotion()
    {
        GetComponent<Rigidbody>().isKinematic = true;
        collision.SetActive(true);
        yield return new WaitForSeconds(0.2f);
        collision.SetActive(false);
        Destroy(gameObject);
    }
}
