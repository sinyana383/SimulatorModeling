using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Взрыв — тот же префаб и приём, что в проекте Plane (PlaneExplosionGroupOne): масштаб объекта увеличивает взрыв,
    /// simulationSpeed замедляет частицы, объект удаляется, когда всё догорит.
    /// </summary>
    public static class RaceExplosion
    {
        private const float Speed = 0.6f;

        public static void Spawn(GameObject prefab, Vector3 position, float scale)
        {
            if (prefab == null) return;

            GameObject explosion = Object.Instantiate(prefab, position, Quaternion.identity);
            explosion.transform.localScale = Vector3.one * scale;

            float duration = 0f;
            foreach (ParticleSystem particles in explosion.GetComponentsInChildren<ParticleSystem>())
            {
                ParticleSystem.MainModule main = particles.main;
                main.simulationSpeed = Speed;
                duration = Mathf.Max(duration, main.duration + main.startLifetime.constantMax);
            }
            Object.Destroy(explosion, Mathf.Max(duration, 1f) / Speed);
        }
    }
}
