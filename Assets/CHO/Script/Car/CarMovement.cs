using UnityEngine;

// 차 이동 계산만 담당.
// 값은 전부 CarStats(업그레이드 포함 최종값)와 CarTuning(조작감 값)에서 읽어옴
// → 값 조정은 Car 루트의 CarStats 인스펙터(튜닝 에셋)에서
public class CarMovement : MonoBehaviour
{
    [SerializeField] private Rigidbody rigid;

    public float currentSpeed;
    private float currentSide;
    private float inputX;
    private float inputY;
    private float forwardAccel;
    private CarStats stats;

    //부스터: StartBoost~StopBoost 사이에는 boostSpeed까지 끌어올리고 유지 (최고속도 제한 무시)
    private float boostSpeed;
    private float boostRate;
    public bool IsBoosting => boostSpeed > 0f;

    public event System.Action<float> OnImpact;//충돌 이벤트

    public CarStats Stats => stats != null ? stats : (stats = CarStats.For(this));
    private CarTuning.MovementSettings Move => Stats.Tuning.movement;
    private CarTuning.SideSettings Side => Stats.Tuning.side;

    public float CurrentSpeed => currentSpeed;
    public float ForwardAccel => forwardAccel;
    public float Acceleration => Stats.Acceleration;
    public float MaxSpeed => Stats.MaxSpeed;//업그레이드 포함 최고속도
    public float TopSpeed => Stats.MaxSpeed;
    public float MinSpeed => Move.minSpeed;
    public float MaxSpeedCap => Move.maxSpeedCap;
    public float CruiseSpeed => Mathf.Lerp(MinSpeed, TopSpeed, Move.cruiseRatio);//아무것도 안 누를 때 머무는 속도
    public float InputX => inputX;
    public float SideRatio
    {
        get
        {
            float sideSpeed = Stats.SideSpeed;
            return sideSpeed > 0f ? currentSide / sideSpeed : 0f;
        }
    }

    public static CarMovement instance;
    private void Awake()
    {
        // CarMovement는 자식(CarMover)에 붙어 있어서 DontDestroyOnLoad/Destroy는 차 루트에 해야 함
        GameObject carRoot = transform.root.gameObject;
        if (instance != null && instance != this)
        {
            Destroy(carRoot);
            return;
        }
        instance = this;
        DontDestroyOnLoad(carRoot);

        if (rigid == null) rigid = GetComponentInParent<Rigidbody>();
        if (rigid == null)
        {
            Debug.LogError("CarMovement: 부모에 Rigidbody가 없습니다.", this);
            enabled = false;
            return;
        }

        rigid.isKinematic = true;//체크
        rigid.interpolation = RigidbodyInterpolation.Interpolate;
        rigid.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        currentSpeed = MinSpeed;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void FixedUpdate()
    {
        Debug.Log(currentSpeed);
        
        float dt = Time.fixedDeltaTime;

        UpdateForward(dt);
        UpdateSide(dt);

        Vector3 next = rigid.position + new Vector3(currentSide, 0f, currentSpeed) * dt;

        CarTuning.SideSettings side = Side;
        if (side.useRoadLimit)
        {
            float min = side.roadCenterX - side.roadHalfWidth;
            float max = side.roadCenterX + side.roadHalfWidth;
            if (next.x < min || next.x > max)
            {
                next.x = Mathf.Clamp(next.x, min, max);
                currentSide = 0f;
            }
        }

        rigid.MovePosition(next);
    }

    private void UpdateForward(float dt)//직진 업데이트
    {
        CarTuning.MovementSettings move = Move;
        float deadZone = Side.inputDeadZone;
        float before = currentSpeed;
        float top = TopSpeed;
        float accel = Stats.Acceleration;
        float target;
        float rate;

        if (inputY < -deadZone)//S: 최저속도까지 브레이크
        {
            target = move.minSpeed;
            rate = move.brake;
        }
        else if (inputY > deadZone)//W: 최고속도까지 가속
        {
            target = top;
            rate = accel;
        }
        else//아무것도 안 누름: 순항 속도(최저~최고 사이 cruiseRatio 지점)로 돌아감
        {
            target = Mathf.Lerp(move.minSpeed, top, move.cruiseRatio);
            //느리면 가속해서 올라가고, 빠르면(W를 뗐을 때) 천천히 내려옴
            rate = currentSpeed < target ? accel : move.coastDecel;
        }

        if (currentSpeed > top)
        {
            target = Mathf.Min(target, top);
            rate = Mathf.Max(rate, move.deceleration);
        }

        //부스터 중: 입력과 상관없이 부스터 속도로 (끝나면 위의 감속으로 최고속도까지 자연스럽게 내려옴)
        if (IsBoosting)
        {
            target = Mathf.Max(target, boostSpeed);
            rate = boostRate;
        }

        currentSpeed = Mathf.MoveTowards(currentSpeed, target, rate * dt);
        forwardAccel = (currentSpeed - before) / dt;
    }

    private void UpdateSide(float dt)//사이드 부분 업데이트
    {
        CarTuning.SideSettings side = Side;
        float sideSpeed = Stats.SideSpeed;
        float input = Mathf.Abs(inputX) < side.inputDeadZone ? 0f : inputX;
        float target = input * sideSpeed;

        float time;
        if (input == 0f)
            time = side.releaseTime;
        else if (currentSide != 0f && Mathf.Sign(target) != Mathf.Sign(currentSide))
            time = side.turnTime;
        else
            time = side.pressTime;

        float rate = sideSpeed / Mathf.Max(time, 0.0001f);
        currentSide = Mathf.MoveTowards(currentSide, target, rate * dt);
    }

    public void SetMove(Vector3 move)
    {
        inputX = move.x;
        inputY = move.y;
    }

    public void DownSpeed(float value)
    {
        float before = currentSpeed;
        currentSpeed = Mathf.Max(MinSpeed, currentSpeed - value * (1f - Stats.ImpactResist));
        OnImpact?.Invoke(before - currentSpeed);
    }

    public void UpSpeed(float value)
    {
        currentSpeed += value;
    }

    //부스터 시작: 지금 속도에서 speed까지 rampTime초 만에 올라가고, StopBoost 전까지 유지
    public void StartBoost(float speed, float rampTime)
    {
        boostSpeed = speed;
        boostRate = Mathf.Max(0f, speed - currentSpeed) / Mathf.Max(rampTime, 0.01f);
    }

    public void StopBoost()
    {
        boostSpeed = 0f;
    }
}
