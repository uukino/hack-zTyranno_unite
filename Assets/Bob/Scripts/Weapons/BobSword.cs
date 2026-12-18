using System.Collections;
using UnityEngine;

public class BobSword : MonoBehaviour
{
    [SerializeField] private GameObject sword;
    [SerializeField] private GameObject collision;
    [SerializeField] private float swingSpeed;
    [SerializeField] private bool isSwordRight = false;
    private float swordAngle;
    private Coroutine coroutine;
    public void Start()
    {
        swordAngle = sword.transform.localEulerAngles.y;
        if (swordAngle > 180f) swordAngle -= 360f;
    }
    public void Attack()
    {
        if (coroutine != null)
        {
            StopCoroutine(coroutine);
        }
        isSwordRight = !isSwordRight;
        coroutine = StartCoroutine(AttackCoroutine());
    }

    private IEnumerator AttackCoroutine()
    {
        collision.SetActive(true);
        while(true)
        {
            sword.transform.localEulerAngles = new Vector3(sword.transform.localEulerAngles.x, sword.transform.localEulerAngles.y + swingSpeed * (isSwordRight?1f:-1f), sword.transform.localEulerAngles.z);
            float angleY = sword.transform.localEulerAngles.y;
            Debug.Log(angleY);
            if (angleY > 180f) angleY -= 360f;
            if (isSwordRight)
            {
                if (angleY > -swordAngle) break;
            }
            else
            {
                if (angleY < swordAngle) break;
            }
            yield return null;
        }
        collision.SetActive(false);
    }
}