using UnityEngine;
using R3;

public class BobScoreManager : MonoBehaviour
{
    readonly ReactiveProperty<int> _score = new(0);
    public ReactiveProperty<int> Score => _score;

    public void AddScore(int value)
    {
        _score.Value += value;
    }
}
