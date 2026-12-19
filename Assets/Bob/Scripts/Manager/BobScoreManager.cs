using UnityEngine;
using R3;

public class BobScoreManager : MonoBehaviour
{
    [SerializeField] private SerializableReactiveProperty<int> _score = new SerializableReactiveProperty<int>(0);
    public ReactiveProperty<int> Score => _score;
}
