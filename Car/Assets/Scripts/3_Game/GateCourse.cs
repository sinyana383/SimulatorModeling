using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Круговая трасса из контрольных точек: ворота нужно проходить по порядку.</summary>
    public sealed class GateCourse : MonoBehaviour
    {
        [SerializeField] private Gate[] _gates;

        private float _startTime = -1f;
        private float _finishTime = -1f;

        public int Passed { get; private set; }
        public int Total => _gates != null ? _gates.Length : 0;
        public bool Finished => Total > 0 && Passed >= Total;

        /// <summary>Время с прохождения первых ворот (или итоговое время круга).</summary>
        public float Elapsed
        {
            get
            {
                if (_startTime < 0f) return 0f;
                return (Finished ? _finishTime : Time.time) - _startTime;
            }
        }

        private void Awake()
        {
            for (int i = 0; i < Total; i++)
                _gates[i].Init(this, i);
        }

        public void OnGateEntered(int index)
        {
            if (Finished || index != Passed) return;   // только по порядку

            if (Passed == 0) _startTime = Time.time;
            Passed++;
            if (Finished) _finishTime = Time.time;
        }

        public void ResetCourse()
        {
            Passed = 0;
            _startTime = -1f;
            _finishTime = -1f;
        }
    }
}
