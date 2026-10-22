
using UnityEngine;
using System;

public class BalloonMovement : MonoBehaviour
{
    [Header("Vertical Movement")]
    [SerializeField] private float minUpSpeed = 1f;
    [SerializeField] private float maxUpSpeed = 3f;

    [Header("Horizontal Direction")]
    [SerializeField] private float minHorizontalSpeed = 0f;
    [SerializeField] private float maxHorizontalSpeed = 1f;

    [Header("Rotation")]
    [SerializeField] private Vector3 rotationAxis = Vector3.up;
    [SerializeField] private float minRotationSpeed = -30f;
    [SerializeField] private float maxRotationSpeed = 30f;

    [Header("Wobble")]
    [SerializeField] private bool enableWobble = true;
    [SerializeField] private float wobbleAmount = 0.5f;
    [SerializeField] private float wobbleFrequency = 2f;

    [Header("Lifetime")]
    [SerializeField] private float lifetime = 15f;

    public event Action OnBalloonDestroyed;

    private float upSpeed;
    private float horizontalSpeed;
    private float rotationSpeed;

    private Vector3 horizontalDirection;
    private float randomOffset;
    private float elapsedTime;
    private bool isDestroying;

    private void Start()
    {
        upSpeed = UnityEngine.Random.Range(
            minUpSpeed, maxUpSpeed
        );

        horizontalSpeed = UnityEngine.Random.Range(
            minHorizontalSpeed, maxHorizontalSpeed
        );

        rotationSpeed = UnityEngine.Random.Range(
            minRotationSpeed, maxRotationSpeed
        );

        float angle = UnityEngine.Random.Range(0f, 360f);

        horizontalDirection = new Vector3(
            Mathf.Cos(angle * Mathf.Deg2Rad),
            0f,
            Mathf.Sin(angle * Mathf.Deg2Rad)
        );

        randomOffset = UnityEngine.Random.Range(0f, 100f);

        if (lifetime > 0f)
            Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        elapsedTime += Time.deltaTime;

        Vector3 movement = Vector3.up * upSpeed;

        movement += horizontalDirection * horizontalSpeed;

        if (enableWobble)
        {
            float wobble = Mathf.Sin(
                elapsedTime * wobbleFrequency + randomOffset
            );

            Vector3 wobbleDirection = Vector3.Cross(
                Vector3.up,
                horizontalDirection
            );

            movement += wobbleDirection * wobble * wobbleAmount;
        }

        transform.position += movement * Time.deltaTime;

        transform.Rotate(
            rotationAxis,
            rotationSpeed * Time.deltaTime,
            Space.Self
        );
    }

    public void Pop()
    {
        if (isDestroying) return;

        isDestroying = true;
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        OnBalloonDestroyed?.Invoke();
    }
}
