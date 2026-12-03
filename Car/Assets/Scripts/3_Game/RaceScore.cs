using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Счёт заезда (как PlaneScoreGroupOne): рамка простого маршрута +1, сложного +3, финиш +5, касание рамки −1.
    /// </summary>
    public sealed class RaceScore : MonoBehaviour
    {
        public int Score { get; private set; }

        // Последнее событие — RaceHud показывает его 2 секунды по центру экрана
        public string LastMessage { get; private set; } = "";
        public float LastMessageTime { get; private set; } = -100f;
        public bool LastWasPenalty { get; private set; }

        public void Add(int points, string label)
        {
            Score += points;
            LastWasPenalty = points < 0;
            LastMessage = points >= 0 ? $"{label}  +{points}" : $"{label}  {points}";
            LastMessageTime = Time.time;
        }
    }
}
