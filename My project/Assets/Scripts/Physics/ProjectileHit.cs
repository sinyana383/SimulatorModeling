using UnityEngine;

public class ProjectileHit : MonoBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private bool destroyOnBalloonHit = true;

    private void OnCollisionEnter(Collision collision)
    {
        BalloonMovement balloon =
            collision.collider.GetComponentInParent<BalloonMovement>();

        if (balloon != null)
        {
            balloon.Pop();

            if (destroyOnBalloonHit)
                Destroy(gameObject);
        }
    }
}