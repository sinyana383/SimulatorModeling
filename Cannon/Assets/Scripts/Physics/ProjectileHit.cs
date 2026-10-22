using UnityEngine;

public class ProjectileHit : MonoBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private bool destroyOnBalloonHit = true;
    // Ядро исчезает после ЛЮБОГО столкновения (земля, мишень, что угодно)
    [SerializeField] private bool destroyOnAnyHit = true;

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

        // Destroy срабатывает в конце кадра, поэтому мишень всё равно успевает получить своё
        // OnCollisionEnter и засчитать попадание (она проверяет QuadraticDrag на этом ядре).
        // Заодно лежащие на земле ядра больше не обрезают линию превью
        if (destroyOnAnyHit)
            Destroy(gameObject);
    }
}
