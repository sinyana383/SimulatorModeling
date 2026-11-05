using System;
using System.Collections.Generic;
using UnityEngine;

// (общая тяга + угловое ускорение)
// в команды тяги для каждого из 4 моторов.
// [DefaultExecutionOrder(100)] потому что сначала DroneThrottle / DroneAutoLevel / DroneMotorAttitude заполняют collective и torque,
// и только потом микшер раскладывает их по моторам в том же физическом шаге.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Rigidbody))]
public class DroneMixer : MonoBehaviour
{
    [SerializeField] private DroneMotor[] motors = new DroneMotor[4];
    // жертвуем высотой, чтобы не грохнуть равновесие дрона, когда маневрируем
    [SerializeField] private bool preserveAttitude = true;

    private Rigidbody body;
    // требуемая суммарная тяга всех моторов, Н.
    private float collective;
    // требуемый момент сил в локальных осях дрона, Н·м. Накапливается за шаг и обнуляется.
    private Vector3 torque;
    // положение мотора относительно центра масс в локальных осях.
    private readonly Vector3[] arms = new Vector3[4];
    // посчитанная тяга для каждого мотора, Н
    private readonly float[] commands = new float[4];

    public IReadOnlyList<DroneMotor> Motors => motors;
    public Rigidbody Body => body;
    
    public bool Saturated { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        
        if (motors is not { Length: 4 })
        {
            Debug.LogError("DroneMixer рассчитан ровно на 4 мотора", this);
            enabled = false;
            return;
        }

        foreach (DroneMotor motor in motors)
        {
            if (motor != null) continue;
            Debug.LogError("Назначьте все 4 мотора в DroneMixer", this);
            enabled = false;
            return;
        }

        CheckSymmetry();
    }
    
    public void SetCollectiveAcceleration(float acceleration)
    {
        collective = Mathf.Max(0f, acceleration) * body.mass; //ma
    }

    // Контроллер просит угловое ускорение α (рад/с², локальные оси), а моторам нужен момент: τ = I·α.
    // Тензор инерции в Unity хранится как 3 числа (inertiaTensor) в "главных осях",
    // повёрнутых относительно дрона на inertiaTensorRotation. Поэтому:
    //   1) переводим α в главные оси,
    //   2) там I диагональный — просто покомпонентно умножаем (Vector3.Scale),
    //   3) поворачиваем результат обратно в локальные оси дрона.
    // "+=" — потому что несколько контроллеров за шаг могут добавить свои вклады (выравнивание + управление).
    // Гироскопический член ω×(I·ω) не учитывается: для медленных поворотов он мал.
    public void AddAngularAcceleration(Vector3 localAcceleration)
    {
        Quaternion principal = body.inertiaTensorRotation;
        Vector3 inPrincipal = Quaternion.Inverse(principal) * localAcceleration;
        torque += principal * Vector3.Scale(body.inertiaTensor, inPrincipal);
    }

    private void FixedUpdate()
    {
        Mix();

        for (int i = 0; i < motors.Length; i++)
        {
            motors[i].Command = commands[i];
            motors[i].Apply(body, Time.fixedDeltaTime);
        }

        // Запросы момента живут один шаг: контроллеры в следующем шаге зададут их заново.
        // collective не обнуляем — DroneThrottle задаёт его каждый шаг через "=", а не "+=".
        torque = Vector3.zero;
    }

    // Решаем обратную задачу: какие тяги T_i дадут нужные collective и torque.
    //
    // Мотор i с тягой T_i вдоль локальной оси Y, стоящий в точке r_i = (x_i, y_i, z_i):
    //   момент r × F = (x, y, z) × (0, T, 0) = (-z·T, 0, x·T)
    //   а ещё реактивный момент винта по Y: yawSign·k·T (k = TorqueCoeffcient)
    // Сумма по всем моторам:
    //   сила   F  = Σ T_i
    //   крен X τx = -Σ z_i·T_i   (наклон вперёд/назад — разница тяги переда и зада)
    //   курс  Y τy =  Σ s_i·k·T_i (рысканье — разница пар моторов, вращающихся в разные стороны)
    //   крен Z τz =  Σ x_i·T_i   (наклон влево/вправо — разница левых и правых)
    //
    // Ищем T_i в виде суммы четырёх слагаемых, каждое отвечает за одну величину:
    //   T_i = F/4  -  τx·z_i/Σz²  +  τz·x_i/Σx²  +  τy·s_i/(4k)
    // Подстановкой проверяется, что каждое слагаемое даёт "свою" величину и ноль остальным,
    // но только если раскладка симметрична: Σx = Σz = Σx·z = Σs = 0 (это и проверяет CheckSymmetry).
    // Например, -τx·z_i/Σz² в τx даёт  -Σ z_i·(-τx·z_i/Σz²) = τx·Σz²/Σz² = τx,
    // а в общую силу — Σ(-τx·z_i/Σz²) = -τx·Σz/Σz² = 0.
    private void Mix()
    {
        float sumX2 = 0f;
        float sumZ2 = 0f;
        for (int i = 0; i < motors.Length; i++)
        {
            // плечи пересчитываются каждый шаг: центр масс или моторы могли сдвинуться.
            arms[i] = Arm(motors[i]);
            sumX2 += arms[i].x * arms[i].x;
            sumZ2 += arms[i].z * arms[i].z;
        }

        // каждому мотору равная доля общей тяги.
        float quarter = collective / motors.Length;
        for (int i = 0; i < motors.Length; i++)
        {
            DroneMotor motor = motors[i];
            commands[i] = quarter
                          // Минус — из-за знака в τx = -Σ z·T: чтобы получить +τx, нужно больше тяги у моторов с z < 0.
                          - torque.x * arms[i].z / sumZ2
                          + torque.z * arms[i].x / sumX2
                          // Деление относится ко всему произведению torque.y·yawSign: это τy·s_i/(4k).
                          // Max(…, 0.0001) — защита от деления на ноль, если k = 0 в инспекторе.
                          + torque.y * motor.yawSign
                          / (motors.Length * Mathf.Max(motor.TorqueCoeffcient, 0.0001f));
        }

        Desaturate();
    }

    // Плечо = позиция мотора в локальных осях дрона минус центр масс
    // (body.centerOfMass тоже в локальных осях). Момент считается именно относительно центра масс.
    private Vector3 Arm(DroneMotor motor)
    {
        Vector3 local = transform.InverseTransformPoint(motor.transform.position);
        return local - body.centerOfMass;
    }


    private void Desaturate()
    {
        // raiseBy — насколько поднять все команды, чтобы самая маленькая стала 0.
        // lowerBy — насколько опустить, чтобы самая большая стала MaxThrust.
        float raiseBy = 0f;
        float lowerBy = 0f;
        for (int i = 0; i < motors.Length; i++)
        {
            raiseBy = Mathf.Max(raiseBy, -commands[i]);
            lowerBy = Mathf.Max(lowerBy, commands[i] - motors[i].MaxThrust);
        }

        Saturated = raiseBy > 0f || lowerBy > 0f;
        if (!preserveAttitude || !Saturated) return;

        // Если мешают оба края сразу (разброс команд больше MaxThrust), приоритет у подъёма:
        // верхний мотор потом обрежется в DroneMotor.Apply — момент будет не полным, но того же знака.
        float shift = raiseBy > 0f ? raiseBy : -lowerBy;
        for (int i = 0; i < motors.Length; i++) commands[i] += shift;
    }
    
    public void CheckSymmetry()
    {
        float sumX = 0f, sumZ = 0f, sumXZ = 0f, sumYaw = 0f;
        foreach (DroneMotor motor in motors)
        {
            Vector3 arm = Arm(motor);
            sumX += arm.x;
            sumZ += arm.z;
            sumXZ += arm.x * arm.z;
            sumYaw += motor.yawSign;
        }

        if (Mathf.Abs(sumX) > 0.01f || Mathf.Abs(sumZ) > 0.01f || Mathf.Abs(sumXZ) > 0.01f || Mathf.Abs(sumYaw) > 0.01f)
        {
            Debug.LogWarning("Моторы расставлены несимметрично или направления вращения не чередуются по диагоналям: формула микшера будет неточной", this);
        }
    }


}
