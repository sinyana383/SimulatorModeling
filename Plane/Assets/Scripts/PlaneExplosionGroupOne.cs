using UnityEngine;

// Взрыв — тот же эффект и тот же приём, что у мишеней пушки (Target.Explode в проекте Cannon):
// префаб VFX/FX_Explosion_A_1_air, масштаб объекта увеличивает весь взрыв (у частиц scalingMode = Hierarchy),
// simulationSpeed замедляет все системы частиц, объект удаляется, когда догорит самая долгая система
public static class PlaneExplosionGroupOne
{
    public static GameObject Spawn(GameObject prefab, Vector3 position, float scale, float speed)
    {
        if (prefab == null) return null;

        GameObject explosion = Object.Instantiate(prefab, position, Quaternion.identity);
        explosion.transform.localScale = Vector3.one * scale;

        float duration = 0f;
        foreach (ParticleSystem particles in explosion.GetComponentsInChildren<ParticleSystem>())
        {
            ParticleSystem.MainModule main = particles.main;
            main.simulationSpeed = speed;
            duration = Mathf.Max(duration, main.duration + main.startLifetime.constantMax);
        }

        Object.Destroy(explosion, duration / Mathf.Max(0.01f, speed));
        return explosion;
    }
}
