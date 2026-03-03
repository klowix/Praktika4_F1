using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class KartController : MonoBehaviour
{
    [SerializeField] private KartConfig _kartConfig;
    [SerializeField] private float _gravity = 9.81f;
    [SerializeField] private float _drivetrainEfficiency = 0.9f;

    public KartEngine _engine;
    public Rigidbody _rb;

    [SerializeField] private Transform _frontLeftWheel, _frontRightWheel, _rearLeftWheel, _rearRightWheel;
    [SerializeField] private Transform _frontLeftSpinningPart, _frontRightSpinningPart, _rearLeftSpinningPart, _rearRightSpinningPart;
    [SerializeField] private Transform _steeringWheel;

    [SerializeField] private InputActionReference _moveActionRef;
    [SerializeField] private InputActionReference _handbrakeActionRef;

    [SerializeField] private float _handbrakeDragMultiplier = 3f;
    [SerializeField] private bool _handbrakeEnabled = true;
    [SerializeField] private float _steeringSpeed = 120f;
    [SerializeField] private float _steeringWheelRotationMultiplier = 4f;

    private Quaternion _flInitRot, _frInitRot, _steeringWheelInitRot;
    private float _throttleInput, _steerInput, _currentSteerAngle;
    private Vector3 _lastVelocity;

    public float _totalRearLongitudinalForce;
    public float _totalFrontLateralForce;
    public float _frontLeftVLat, _frontRightVLat, _rearLeftVLat, _rearRightVLat;
    public float _acceleration;
    public bool _isHandbrakePressed;
    public float _originalLateralStiffness;
    public float _frontLeftNormalForce, _frontRightNormalForce, _rearLeftNormalForce, _rearRightNormalForce;

    private void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _originalLateralStiffness = _kartConfig.frontLateralStiffness;

        ComputeStaticWheelLoads();

        if (_frontLeftWheel) _flInitRot = _frontLeftWheel.localRotation;
        if (_frontRightWheel) _frInitRot = _frontRightWheel.localRotation;
        if (_steeringWheel) _steeringWheelInitRot = _steeringWheel.localRotation;
    }

    private void OnEnable()
    {
        _moveActionRef?.action.Enable();
        _handbrakeActionRef?.action.Enable();
    }

    private void OnDisable()
    {
        _moveActionRef?.action.Disable();
        _handbrakeActionRef?.action.Disable();
    }

    private void Update()
    {
        ReadInput();
        RotateFrontWheels();
        SpinWheels();
    }

    private void FixedUpdate()
    {
        _acceleration = (_rb.linearVelocity - _lastVelocity).magnitude / Time.fixedDeltaTime;
        _lastVelocity = _rb.linearVelocity;

        _totalRearLongitudinalForce = 0f;
        _totalFrontLateralForce = 0f;

        ApplyWheelForces(_frontLeftWheel, _frontLeftNormalForce, false);
        ApplyWheelForces(_frontRightWheel, _frontRightNormalForce, false);
        ApplyWheelForces(_rearLeftWheel, _rearLeftNormalForce, true);
        ApplyWheelForces(_rearRightWheel, _rearRightNormalForce, true);
    }

    private void ComputeStaticWheelLoads()
    {
        float totalWeight = _rb.mass * _gravity;
        float frontWeight = totalWeight * _kartConfig.frontAxleShare;
        float rearWeight = totalWeight * (1f - _kartConfig.frontAxleShare);

        _frontLeftNormalForce = _frontRightNormalForce = frontWeight * 0.5f;
        _rearLeftNormalForce = _rearRightNormalForce = rearWeight * 0.5f;
    }

    private void ReadInput()
    {
        Vector2 move = _moveActionRef.action.ReadValue<Vector2>();
        _steerInput = Mathf.Clamp(move.x, -1f, 1f);
        _throttleInput = Mathf.Clamp(move.y, -1f, 1f);
        _isHandbrakePressed = _handbrakeActionRef.action.ReadValue<float>() > 0.5f;
    }

    private void RotateFrontWheels()
    {
        _currentSteerAngle = Mathf.MoveTowards(_currentSteerAngle, _kartConfig.maxSteerAngle * _steerInput, _steeringSpeed * Time.deltaTime);
        Quaternion steerRotation = Quaternion.Euler(0f, _currentSteerAngle, 0f);

        if (_frontLeftWheel) _frontLeftWheel.localRotation = _flInitRot * steerRotation;
        if (_frontRightWheel) _frontRightWheel.localRotation = _frInitRot * steerRotation;

        if (_steeringWheel)
        {
            float wheelAngle = _currentSteerAngle * _steeringWheelRotationMultiplier;
            _steeringWheel.localRotation = _steeringWheelInitRot * Quaternion.Euler(0f, -wheelAngle, 0f);
        }
    }

    private void ApplyWheelForces(Transform wheel, float normalForce, bool isDriven)
    {
        if (!wheel || !_rb) return;

        Vector3 wheelPos = wheel.position;
        Vector3 wheelForward = wheel.forward;
        Vector3 wheelRight = wheel.right;
        Vector3 v = _rb.GetPointVelocity(wheelPos);

        float vLong = Vector3.Dot(v, wheelForward);
        float vLat = Vector3.Dot(v, wheelRight);
        float Fx = 0f, Fy = 0f;

        if (wheel == _frontLeftWheel) _frontLeftVLat = vLat;
        else if (wheel == _frontRightWheel) _frontRightVLat = vLat;
        else if (wheel == _rearLeftWheel) _rearLeftVLat = vLat;
        else if (wheel == _rearRightWheel) _rearRightVLat = vLat;

        bool hbActive = _isHandbrakePressed && isDriven && _handbrakeEnabled;

        if (isDriven)
        {
            float speedAlongForward = Vector3.Dot(_rb.linearVelocity, transform.forward);
            float engineTorque = _engine.Simulate(_throttleInput, speedAlongForward, Time.fixedDeltaTime);
            float wheelTorque = (engineTorque * _kartConfig.gearRatio * _drivetrainEfficiency) * 0.5f;

            if (!hbActive) Fx += wheelTorque / _kartConfig.wheelRadius;
        }

        float currentRollRes = hbActive ? _kartConfig.rollingResistance * _handbrakeDragMultiplier : _kartConfig.rollingResistance;

        if (hbActive) Fx += -Mathf.Sign(vLong) * normalForce * _kartConfig.frictionCoefficient * 0.8f;
        Fx -= currentRollRes * vLong;

        float currentLatStiff = hbActive ? 0f : _kartConfig.frontLateralStiffness;
        Fy -= currentLatStiff * vLat;

        float currentFriction = hbActive ? _kartConfig.frictionCoefficient * 0.3f : _kartConfig.frictionCoefficient;
        float frictionLimit = currentFriction * normalForce;
        float forceLength = Mathf.Sqrt(Fx * Fx + Fy * Fy);

        if (forceLength > frictionLimit && forceLength > 1e-6f)
        {
            float scale = frictionLimit / forceLength;
            Fx *= scale;
            Fy *= scale;
        }

        if (isDriven) _totalRearLongitudinalForce += Fx;
        else _totalFrontLateralForce += Mathf.Abs(Fy);

        _rb.AddForceAtPosition(wheelForward * Fx + wheelRight * Fy, wheelPos, ForceMode.Force);
    }

    private void SpinWheels()
    {
        if (!_rb || _kartConfig.wheelRadius <= 0f) return;

        float speedAlongForward = Vector3.Dot(_rb.linearVelocity, transform.forward);
        float circumference = 2 * Mathf.PI * _kartConfig.wheelRadius;
        float rotationAngle = (speedAlongForward / circumference) * 360f * Time.deltaTime;

        if (_frontLeftSpinningPart) _frontLeftSpinningPart.Rotate(Vector3.right, rotationAngle, Space.Self);
        if (_frontRightSpinningPart) _frontRightSpinningPart.Rotate(Vector3.right, rotationAngle, Space.Self);
        if (_rearLeftSpinningPart) _rearLeftSpinningPart.Rotate(Vector3.right, rotationAngle, Space.Self);
        if (_rearRightSpinningPart) _rearRightSpinningPart.Rotate(Vector3.right, rotationAngle, Space.Self);
    }
}