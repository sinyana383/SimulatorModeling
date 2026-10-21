using System;
using UnityEngine;

// Летающая мишень. Параметры задаёт TargetSpawner через Init
[RequireComponent(typeof(Rigidbody))]
public class Target : MonoBehaviour
{
    [SerializeField] private Color _hitColor = Color.red;
    [SerializeField] private float _destroyDelayAfterHit = 2f;

    public event Action OnTargetHit;
    public event Action OnTargetDestroyed;

    private Rigidbody _rigidbody;
    private float _mass;
    private float _radius;
    private bool _isHit; // защита от повторного засчитывания: ядро может касаться мишени несколько кадров подряд

    public float Mass => _mass;
    public float Radius => _radius;
    public bool IsHit => _isHit;

    public void Init(float mass, float radius, Vector3 velocity, float lifetime)
    {
        // Берём здесь, а не в Awake: Init может вызваться раньше, чем Awake успеет отработать
        _rigidbody = GetComponent<Rigidbody>();
        _mass = mass;
        _radius = radius;

        // Диаметр сферы-примитива равен 1, поэтому масштаб 2r даёт коллайдеру радиус r
        transform.localScale = Vector3.one * (2f * _radius);

        _rigidbody.mass = _mass;
        _rigidbody.useGravity = false; // мишень «летит» — гравитация на неё не действует
        _rigidbody.linearDamping = 0f;  // и не тормозит, летит с постоянной скоростью
        _rigidbody.linearVelocity = velocity;

        // Не пойманная мишень исчезает сама
        Destroy(gameObject, lifetime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (_isHit) return;

        // «Столкнулось именно ядро» — у ядра есть QuadraticDrag. Земля, другие мишени и т.п. не считаются
        if (collision.collider.GetComponent<QuadraticDrag>() == null) return;

        _isHit = true;

        // Красим попавшую мишень (у шара два рендерера — купол и корзина, красим все).
        // В URP у Lit-шейдера основной цвет помечен [MainColor], поэтому material.color меняет именно его.
        // .materials (а не sharedMaterials) создаёт копии — другие шары того же цвета не перекрасятся
        foreach (Renderer targetRenderer in GetComponentsInChildren<Renderer>())
        {
            foreach (Material material in targetRenderer.materials)
                material.color = _hitColor;
        }

        // Сбитая мишень падает на землю и вскоре исчезает
        _rigidbody.useGravity = true;
        Destroy(gameObject, _destroyDelayAfterHit);

        OnTargetHit?.Invoke();
    }

    private void OnDestroy()
    {
        OnTargetDestroyed?.Invoke();
    }
}
