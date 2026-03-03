using UnityEngine;

public class UI : MonoBehaviour
{
    [SerializeField] private KartController kart;

    private GUIStyle header, normal, warning;
    private bool isInit;

    private void Awake()
    {
        if (kart == null) kart = FindFirstObjectByType<KartController>();
    }

    private void InitGUI()
    {
        header = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 14 };
        normal = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = false };
        warning = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 13 };

        isInit = true;
    }

    private void OnGUI()
    {
        if (kart == null) return;
        if (!isInit) InitGUI();

        GUILayout.BeginArea(new Rect(10, 10, 320, 320), GUI.skin.box);

        GUILayout.Label("ТЕЛЕМЕТРИЯ КАРТА", header);
        GUILayout.Space(10);

        float speedKmh = kart._rb.linearVelocity.magnitude * 3.6f;

        GUILayout.Label($"Скорость: {speedKmh:F1} км/ч", normal);
        GUILayout.Label($"RPM: {kart._engine.CurrentRpm:F0}", normal);
        GUILayout.Label($"Момент: {kart._engine.CurrentTorque:F0} Нм", normal);
        GUILayout.Label($"Ускорение: {kart._acceleration:F1} м/с²", normal);
        GUILayout.Label($"Fx (задняя ось): {kart._totalRearLongitudinalForce:F0} Н", normal);
        GUILayout.Label($"Fy (передняя ось): {kart._totalFrontLateralForce:F0} Н", normal);

        GUILayout.Space(10);
        GUILayout.Label("Скольжение колес:", header);

        GUILayout.Label($"Перед: L {kart._frontLeftVLat:F2} | R {kart._frontRightVLat:F2}", normal);
        GUILayout.Label($"Зад: L {kart._rearLeftVLat:F2} | R {kart._rearRightVLat:F2}", normal);

        GUILayout.Space(10);

        if (kart._isHandbrakePressed)
        {
            GUILayout.Label("РУЧНОЙ ТОРМОЗ АКТИВЕН", warning);
        }

        GUILayout.EndArea();
    }
}