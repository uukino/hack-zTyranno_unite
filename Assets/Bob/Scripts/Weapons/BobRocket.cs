using System.Collections;
using UnityEngine;

public class BobRocket : MonoBehaviour
{
    [SerializeField] private GameObject rocket;
    [SerializeField] private GameObject collision;
    [SerializeField] private GameObject effect;
    [SerializeField] private float changeSizeSpeed = 0.1f;
    [SerializeField] private float changeSize = 0.1f;
    [SerializeField] private AudioSource explosion;
    private float time = 0f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Update()
    {
        time += Time.deltaTime;
        float size = Mathf.Sin(time * changeSizeSpeed) * changeSize;
        rocket.transform.localScale += new Vector3(size, size, size);
    }
    private void OnCollisionStay(Collision collision)
    {
        StartCoroutine(Explotion());
    }
    private IEnumerator Explotion()
    {
        explosion.Play();
        GetComponent<Rigidbody>().isKinematic = true;
        rocket.SetActive(false);
        collision.SetActive(true);
        effect.SetActive(true);
        effect.transform.eulerAngles = new Vector3(0, 0, 0);
        yield return new WaitForSeconds(0.2f);
        collision.SetActive(false);
        yield return new WaitForSeconds(2f);
        Destroy(gameObject);
    }
}
