using UnityEngine;
using Cysharp.Threading.Tasks;

public class BobSpecialAttack : MonoBehaviour
{
    [SerializeField] private GameObject specialAttackEffectPrefab;
    [SerializeField] private GameObject specialAttackColliderPrefab;
    [SerializeField] private float specialAttackDuration = 2f;


    public void ActivateSpecialAttack()
    {
        
    }


    async public void ShowEffect()
    {
        specialAttackEffectPrefab.SetActive(true);
        await UniTask.Delay((int)(specialAttackDuration * 1000));
        specialAttackEffectPrefab.SetActive(false);
    }

    async public void SetActiveCollision(bool isActive)
    {
        specialAttackColliderPrefab.SetActive(isActive);
        await UniTask.Delay((int)(specialAttackDuration * 1000));
        specialAttackColliderPrefab.SetActive(false);
    }
}