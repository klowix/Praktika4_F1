using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class KartAero : MonoBehaviour
{
    [SerializeField] private float airDensity = 1.225f;
    [SerializeField] private float frontalArea = 0.6f;
    [SerializeField] private Transform rearWing;
    [SerializeField] private float wingArea = 0.4f;
    [SerializeField] private float liftCoefficientSlope = 0.05f;

    [SerializeField] private float groundEffectStrength = 3000f;
    [SerializeField] private float groundRayLength = 1.0f;

    [Header("DRS System")]
    [SerializeField] private InputActionReference drsAction;
    [SerializeField] private float normalDragCoeff = 0.9f;
    [SerializeField] private float drsDragCoeff = 0.6f;
    [SerializeField] private float normalWingAngle = 20f;
    [SerializeField] private float drsWingAngle = 0f;

    public bool IsDRSActive { get; private set; }
    public float CurrentWingAngle { get; private set; }
    public float CurrentDrag { get; private set; }
    public float CurrentDownforce { get; private set; }

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void OnEnable() => drsAction?.action.Enable();
    private void OnDisable() => drsAction?.action.Disable();

    private void Update()
    {
        if (drsAction != null && drsAction.action != null)
        {
            IsDRSActive = drsAction.action.IsPressed();
        }
    }

    private void FixedUpdate()
    {
        Vector3 v = rb.linearVelocity;
        float sqrSpeed = v.sqrMagnitude;

        if (sqrSpeed < 0.01f)
        {
            CurrentDrag = 0f;
            CurrentDownforce = 0f;
            return;
        }

        CurrentWingAngle = IsDRSActive ? drsWingAngle : normalWingAngle;
        float currentDragCoeff = IsDRSActive ? drsDragCoeff : normalDragCoeff;
        float dynamicPressure = 0.5f * airDensity * sqrSpeed;

        // Drag (Сопротивление)
        CurrentDrag = dynamicPressure * currentDragCoeff * frontalArea;
        rb.AddForce(-v.normalized * CurrentDrag, ForceMode.Force);

        // Downforce (Антикрыло)
        if (rearWing != null)
        {
            float cl = liftCoefficientSlope * (CurrentWingAngle * Mathf.Deg2Rad);
            CurrentDownforce = dynamicPressure * cl * wingArea;
            rb.AddForceAtPosition(-transform.up * CurrentDownforce, rearWing.position, ForceMode.Force);
        }

        // Граунд-эффект
        if (Physics.Raycast(transform.position, -transform.up, out RaycastHit hit, groundRayLength))
        {
            float h = Mathf.Max(hit.distance, 0.01f);
            rb.AddForce(-transform.up * (groundEffectStrength / h), ForceMode.Force);
        }
    }
}