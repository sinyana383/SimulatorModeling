using UnityEngine;

// Счёт, как в пушке: каждое попадание добавляет очки.
// Рамка маршрута +1, бонусная рамка +2…+3, посадка +5
public class PlaneScoreGroupOne : MonoBehaviour
{
    public int Score { get; private set; }

    // Последнее событие — HUD показывает его 2 секунды по центру экрана
    public string LastMessage { get; private set; } = "";
    public float LastMessageTime { get; private set; } = -100f;

    public void Add(int points, string label)
    {
        Score += points;
        LastMessage = $"{label}  +{points}";
        LastMessageTime = Time.time;
    }
}
