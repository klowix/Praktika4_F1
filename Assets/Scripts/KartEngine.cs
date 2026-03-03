using UnityEngine;

public class KartEngine : MonoBehaviour
{
    [SerializeField] private KartConfig _kartConfig;

    [SerializeField] private float _idleRpm = 1000f;
    [SerializeField] private float _maxRpm = 8000f;
    [SerializeField] private float _revLimiterRpm = 7500f;
    [SerializeField] private float _throttleResponse = 5f;
    [SerializeField] private float _engineFrictionCoeff = 0.02f;
    [SerializeField] private float _loadTorqueCoeff = 5f;

    public float CurrentRpm { get; private set; }
    public float CurrentTorque { get; private set; }
    public float SmoothedThrottle { get; private set; }
    public float RevLimiterFactor { get; private set; } = 1f;

    private float _invInertiaFactor;

    private void Start()
    {
        CurrentRpm = _idleRpm;
        _maxRpm = _kartConfig.maxRpm;
        _invInertiaFactor = 60f / (2f * Mathf.PI * Mathf.Max(_kartConfig.engineInertia, 0.0001f));
    }

    public float Simulate(float throttleInput, float forwardSpeed, float deltaTime)
    {
        SmoothedThrottle = Mathf.MoveTowards(SmoothedThrottle, Mathf.Clamp(throttleInput, -1f, 1f), _throttleResponse * deltaTime);

        RevLimiterFactor = Mathf.Clamp01(1f - (CurrentRpm - _revLimiterRpm) / Mathf.Max(1f, _maxRpm - _revLimiterRpm));

        float driveTorque = _kartConfig.engineTorqueCurve.Evaluate(CurrentRpm) * (SmoothedThrottle * RevLimiterFactor);
        float frictionTorque = _engineFrictionCoeff * CurrentRpm;
        float loadTorque = _loadTorqueCoeff * Mathf.Abs(forwardSpeed);

        float netTorque = driveTorque - frictionTorque - loadTorque;
        CurrentRpm += (netTorque * _invInertiaFactor) * deltaTime;
        CurrentRpm = Mathf.Clamp(CurrentRpm, _idleRpm, _maxRpm);

        CurrentTorque = driveTorque;
        return CurrentTorque;
    }
}