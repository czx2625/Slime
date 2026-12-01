using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    // =========================================================
    // 单例，方便 UIManager 调用环视功能
    // =========================================================
    public static CameraFollow Instance { get; private set; }

    public enum MassCompensationMode
    {
        None,       // 不补偿，直接用原始速度（老行为）
        Linear,     // f(m) = 2 - m        （温和）
        Inverse,    // f(m) = 1 / m        （推荐默认）
        Power       // f(m) = (ref/m)^p    （可调，p=1 即 Inverse）
    }

    [Header("目标与偏移")]
    public Transform target;
    public Vector3 offset = new Vector3(0f, 2f, -10f);
    public bool snapOnStart = true;

    [Header("速度采样")]
    public Rigidbody2D targetRb2D;
    public float velocitySmoothTime = 0.12f;

    [Header("水平跟随")]
    public float smoothSpeed = 6f;
    public float deadZoneHalfWidth = 1.5f;
    public float lookAheadDistance = 3f;
    public float lookAheadStartSpeed = 4f;
    public float lookAheadFullSpeed = 9f;
    public float lookAheadSmoothSpeed = 4f;

    [Header("垂直：偏移与速度挂钩")]
    public float verticalOffsetMaxDistance = 3f;
    public float verticalOffsetStartSpeed = 1.5f;
    public float verticalOffsetFullSpeed = 12f;
    public float verticalOffsetSmoothSpeed = 4f;
    public bool verticalOffsetOnRise = false;

    [Header("垂直：跟随速度随速度提升")]
    public float verticalSmoothSpeed = 8f;
    public float verticalMaxSmoothSpeed = 20f;
    public float fallSpeedForMaxBoost = 12f;

    [Header("垂直：可选小死区（0 = 完全居中）")]
    public float verticalDeadZoneHalfHeight = 0f;

    [Header("质量补偿（关键）")]
    [Tooltip("补偿模式：把实际垂直速度换算成基准质量下的等效速度")]
    public MassCompensationMode massCompensationMode = MassCompensationMode.Inverse;

    [Tooltip("手动质量；若填了 targetRb2D 则优先用它自身的 mass")]
    public float manualMass = 1f;

    [Tooltip("Power 模式的参考质量，mass = referenceMass 时补偿为 1")]
    public float referenceMass = 1f;

    [Tooltip("Power 模式的指数；1 = 等价 Inverse；调小更温和，调大更激进")]
    public float massCompensationPower = 1f;

    [Header("锁定 Y")]
    public bool lockY = false;

    [Header("调试")]
    public bool drawGizmo = true;
    [Tooltip("在 Console 打印质量因子与等效速度，用于挑模式")]
    public bool debugMassFactor = false;


    // =========================================================
    // 【新增】环视功能参数
    // =========================================================
    public bool IsPanning { get; private set; }

    [Header("Camera Panning 环视功能")]  
    [Tooltip("环视移动速度（暴露给面板调整）")]
    public float panSpeed = 15f;

    [Tooltip("环视时的摄像机视野大小，0表示不改变视野")]
    public float panZoomSize = 8f;

    [Tooltip("是否平滑回归（勾选为快速飞回，取消为瞬间传回）")]
    public bool smoothReturn = true;

    [Tooltip("平滑回归的速度")]
    public float returnSpeed = 5f;

    [Tooltip("摄像机环视范围限制 (X轴左/右界限，Y轴下/上界限)")]
    public Vector2 panLimitX = new Vector2(-10, 10);
    public Vector2 panLimitY = new Vector2(-5, 15);


    // =========================================================
    // 内部变量
    // =========================================================
    private Vector3 lastTargetPos;
    private Vector3 smoothedVelocity;
    private float currentLookAheadX;
    private float currentOffsetY;
    private float initialY;

    // 环视相关变量
    private Camera cam;
    private float defaultZoom;
    private Vector3 panStartPos;   // 记录刚按下环视按钮时的位置（作为限制范围的基准点）
    private Vector3 panTargetPos;  // 环视时摄像机想要移动到的目标点
    private bool isReturning = false; // 是否正在飞回角色


    private void Awake()
    {
        // 设置单例
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        cam = GetComponent<Camera>();
        if (cam != null) defaultZoom = cam.orthographicSize;
    }

    private void Start()
    {
        initialY = transform.position.y;
        if (target != null)
        {
            lastTargetPos = target.position;
            if (snapOnStart) transform.position = target.position + offset;
        }
    }

    private void LateUpdate()
    {
        // =========================================================
        // 状态一：正在平滑飞回角色
        // =========================================================
        if (isReturning)
        {
            // 使用 UnscaledDeltaTime 防止暂停时卡死
            transform.position = Vector3.Lerp(transform.position, panStartPos, Time.unscaledDeltaTime * returnSpeed);
            if (cam != null) cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, defaultZoom, Time.unscaledDeltaTime * returnSpeed);

            // 判断是否已经回到原点附近
            if (Vector3.Distance(transform.position, panStartPos) < 0.05f)
            {
                transform.position = panStartPos;
                if (cam != null) cam.orthographicSize = defaultZoom;

                isReturning = false;
                IsPanning = false;
            }
            return;
        }

        // =========================================================
        // 状态二：正在自由环视
        // =========================================================
        if (IsPanning)
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            // 计算目标位置
            panTargetPos.x += h * panSpeed * Time.unscaledDeltaTime;
            panTargetPos.y += v * panSpeed * Time.unscaledDeltaTime;

            // 限制边界（以刚开始环视的点为基准，加上面板设置的偏移量）
            panTargetPos.x = Mathf.Clamp(panTargetPos.x, panStartPos.x + panLimitX.x, panStartPos.x + panLimitX.y);
            panTargetPos.y = Mathf.Clamp(panTargetPos.y, panStartPos.y + panLimitY.x, panStartPos.y + panLimitY.y);

            // 平滑移动到目标位置
            transform.position = Vector3.Lerp(transform.position, panTargetPos, Time.unscaledDeltaTime * 15f);
            return; // 环视期间不执行下面的跟随逻辑
        }

        // =========================================================
        // 状态三：正常跟随
        // =========================================================
        if (target == null) return;
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);

        // ---------- 原始速度 ----------
        Vector3 rawVelocity;
        if (targetRb2D != null)
        {
            Vector2 v = GetRigidbodyVelocity();
            rawVelocity = new Vector3(v.x, v.y, 0f);
            lastTargetPos = target.position;
        }
        else
        {
            rawVelocity = (target.position - lastTargetPos) / dt;
            lastTargetPos = target.position;
        }
        float velK = 1f - Mathf.Exp(-dt / Mathf.Max(velocitySmoothTime, 0.0001f));
        smoothedVelocity = Vector3.Lerp(smoothedVelocity, rawVelocity, velK);

        // ---------- 质量补偿 ----------
        float mass = GetTargetMass();
        float massFactor = GetMassFactor(mass);
        float vy = smoothedVelocity.y;
        float effectiveVy = vy * massFactor;
        float absEffVy = Mathf.Abs(effectiveVy);

        if (debugMassFactor)
        {
            Debug.Log($"[Cam] mass={mass:F2} factor={massFactor:F3} " +
                      $"vy={vy:F2} → effVy={effectiveVy:F2}");
        }

        Vector3 pos = transform.position;

        // ---------- 水平：死区 + 前瞻 ----------
        float targetLookX = 0f;
        float absVx = Mathf.Abs(smoothedVelocity.x);
        if (absVx > lookAheadStartSpeed && lookAheadFullSpeed > lookAheadStartSpeed)
        {
            float n = Mathf.InverseLerp(lookAheadStartSpeed, lookAheadFullSpeed, absVx);
            targetLookX = Mathf.Sign(smoothedVelocity.x) * n * lookAheadDistance;
        }
        currentLookAheadX = Mathf.Lerp(
            currentLookAheadX, targetLookX, 1f - Mathf.Exp(-lookAheadSmoothSpeed * dt));

        float desiredX = target.position.x + offset.x + currentLookAheadX;
        float hT = 1f - Mathf.Exp(-smoothSpeed * dt);
        pos.x = deadZoneHalfWidth > 0.0001f
            ? Mathf.Lerp(pos.x, DeadZoneTarget(pos.x, desiredX, deadZoneHalfWidth), hT)
            : Mathf.Lerp(pos.x, desiredX, hT);

        // ---------- 垂直：偏移 + 跟随速度 ----------
        if (lockY)
        {
            pos.y = initialY;
        }
        else
        {
            // 1) 目标偏移
            float targetOffsetY = 0f;
            bool allowOffset = verticalOffsetOnRise || effectiveVy < 0f;
            if (allowOffset && absEffVy > verticalOffsetStartSpeed
                && verticalOffsetFullSpeed > verticalOffsetStartSpeed)
            {
                float n = Mathf.InverseLerp(verticalOffsetStartSpeed, verticalOffsetFullSpeed, absEffVy);
                targetOffsetY = Mathf.Sign(effectiveVy) * n * verticalOffsetMaxDistance;
            }
            currentOffsetY = Mathf.Lerp(
                currentOffsetY, targetOffsetY, 1f - Mathf.Exp(-verticalOffsetSmoothSpeed * dt));

            float desiredY = target.position.y + offset.y + currentOffsetY;

            // 2) 动态跟随速度
            float fallSpeed = Mathf.Max(0f, -effectiveVy);
            float fallT = Mathf.Clamp01(fallSpeed / Mathf.Max(fallSpeedForMaxBoost, 0.0001f));
            float vSmooth = Mathf.Lerp(verticalSmoothSpeed, verticalMaxSmoothSpeed, fallT);

            float targetY = verticalDeadZoneHalfHeight > 0.0001f
                ? DeadZoneTarget(pos.y, desiredY, verticalDeadZoneHalfHeight)
                : desiredY;

            float vT = 1f - Mathf.Exp(-vSmooth * dt);
            pos.y = Mathf.Lerp(pos.y, targetY, vT);
        }

        pos.z = Mathf.Lerp(pos.z, target.position.z + offset.z, 1f - Mathf.Exp(-smoothSpeed * dt));
        transform.position = pos;
    }


    // =========================================================
    // 【新增】环视功能控制方法（供 UIManager 调用）
    // =========================================================
    public void StartPanning()
    {
        IsPanning = true;
        isReturning = false;

        panStartPos = transform.position; // 记录起始位置
        panTargetPos = transform.position;

        // 改变视野大小
        if (cam != null && panZoomSize > 0)
        {
            cam.orthographicSize = panZoomSize;
        }
    }

    public void StopPanning()
    {
        if (!IsPanning) return;
        IsPanning = false;

        if (smoothReturn)
        {
            isReturning = true; // 开启平滑飞回状态，LateUpdate 会接管
        }
        else
        {
            // 瞬间传送回原位并恢复视野
            transform.position = panStartPos;
            if (cam != null) cam.orthographicSize = defaultZoom;
        }
    }


    // =========================================================
    // 辅助计算逻辑
    // =========================================================
    private float GetTargetMass()
    {
        if (targetRb2D != null) return targetRb2D.mass;
        return manualMass;
    }

    private float GetMassFactor(float mass)
    {
        switch (massCompensationMode)
        {
            case MassCompensationMode.None:
                return 1f;

            case MassCompensationMode.Linear:
                return Mathf.Max(2f - mass, 0.05f);

            case MassCompensationMode.Inverse:
                return mass > 0.0001f ? 1f / mass : 1f;

            case MassCompensationMode.Power:
                float rm = Mathf.Max(referenceMass, 0.0001f);
                float m = Mathf.Max(mass, 0.0001f);
                return Mathf.Pow(rm / m, massCompensationPower);

            default:
                return 1f;
        }
    }

    private Vector2 GetRigidbodyVelocity()
    {
#if UNITY_6000_0_OR_NEWER
        return targetRb2D.linearVelocity;
#else
        return targetRb2D.velocity;
#endif
    }

    private static float DeadZoneTarget(float current, float desired, float halfSize)
    {
        float delta = desired - current;
        if (Mathf.Abs(delta) <= halfSize) return current;
        return desired - Mathf.Sign(delta) * halfSize;
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawGizmo || target == null) return;
        Vector3 center = target.position + offset;

        if (deadZoneHalfWidth > 0.0001f)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position, new Vector3(deadZoneHalfWidth * 2f, 0.01f, 0.01f));
        }

        Gizmos.color = Color.magenta;
        Gizmos.DrawLine(center + Vector3.down * verticalOffsetMaxDistance,
                        center + Vector3.up * verticalOffsetMaxDistance);

        if (verticalDeadZoneHalfHeight > 0.0001f && !lockY)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position, new Vector3(0.01f, verticalDeadZoneHalfHeight * 2f, 0.01f));
        }
    }
}