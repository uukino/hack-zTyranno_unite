using System.Collections;
using UnityEngine;

public class BobSword : MonoBehaviour
{
    [SerializeField] private GameObject collision;
    [SerializeField] private float attackRate = 0.1f;
    private Coroutine coroutine;
    public void Attack()
    {
        if (coroutine != null)
        {
            StopCoroutine(coroutine);
        }
        coroutine = StartCoroutine(AttackCoroutine());
    }

    private IEnumerator AttackCoroutine()
    {
        yield return new WaitForSeconds(attackRate);
        collision.SetActive(true);
        yield return new WaitForSeconds(0.1f);
        collision.SetActive(false);
    }
}