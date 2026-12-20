using UnityEngine;
using R3;

public class BobScoreManager : MonoBehaviour
{
    readonly ReactiveProperty<int> _score = new(0);
    public ReactiveProperty<int> Score => _score;
    private int ko;
    public int KO => ko;
    readonly Subject<int> _receiveScore = new();
    public Subject<int> ReceiveScore => _receiveScore;
    readonly ReactiveProperty<int> _specialMeter = new(0);
    public ReactiveProperty<int> SpecialMeter => _specialMeter;
    readonly ReactiveProperty<int> _specialMeterMax = new(800);
    public ReactiveProperty<int> SpecialMeterMax => _specialMeterMax;

    public void AddScore(int value)
    {
        _score.Value += value;
        ko++;
        _receiveScore.OnNext(value);
    }

    public void AddSpecialMeter(int value)
    {
        _specialMeter.Value += value;
    }
}
