using UnityEngine;

// Счёт — как в пушке (GameHud: «СЧЁТ» и «Точность»):
//   попадание = пролёт сквозь рамку (основная рамка маршрута +1, бонусная +2…+3 — в трудных зонах);
//   промах    = пролетели плоскость рамки рядом с ней, но мимо проёма;
//   точность  = попадания / (попадания + промахи), как попадания / выстрелы у пушки.
// Посадка после всех рамок даёт отдельный бонус (на точность не влияет)
public class PlaneScoreGroupOne : MonoBehaviour
{
    [SerializeField, Min(0)] private int _landingBonus = 5;

    public int Score { get; private set; }
    public int Hits { get; private set; }
    public int Misses { get; private set; }
    public int BonusFrames { get; private set; }
    public int Accuracy => Hits + Misses > 0 ? Mathf.RoundToInt(100f * Hits / (Hits + Misses)) : 0;

    // Последнее событие — для всплывающей надписи в HUD
    public string LastMessage { get; private set; } = "";
    public float LastMessageTime { get; private set; } = -100f;

    public void RegisterHit(int points, string label, bool bonusFrame)
    {
        Hits++;
        if (bonusFrame) BonusFrames++;
        Score += points;
        Show($"<color=#7f7>+{points}</color>  {label}");
    }

    public void RegisterMiss(string label)
    {
        Misses++;
        Show($"<color=#f77>Мимо</color>  {label}");
    }

    public void RegisterLanding()
    {
        Score += _landingBonus;
        Show($"<color=#7f7>+{_landingBonus}</color>  посадка");
    }

    private void Show(string message)
    {
        LastMessage = message;
        LastMessageTime = Time.time;
    }
}
