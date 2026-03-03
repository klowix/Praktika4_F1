using UnityEngine;

public class UISuspension : MonoBehaviour
{
    [SerializeField] private CarSuspension susp;
    [SerializeField] private KartAero aero;

    private GUIStyle header, normal, drsStyle;
    private bool isInit;

    private void Awake()
    {
        if (susp == null) susp = FindFirstObjectByType<CarSuspension>();
        if (aero == null) aero = FindFirstObjectByType<KartAero>();
    }

    private void InitGUI()
    {
        header = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 14 };

        normal = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = false };

        drsStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 14 };

        isInit = true;
    }

    private void OnGUI()
    {
        if (susp == null || aero == null || !Application.isPlaying) return;
        if (!isInit) InitGUI();

        GUILayout.BeginArea(new Rect(Screen.width - 340, 10, 330, 700), GUI.skin.box);

        float speedMs = susp.rb.linearVelocity.magnitude;
        float speedKmh = speedMs * 3.6f;


        GUILayout.Label("ОБЩАЯ ТЕЛЕМЕТРИЯ", header);
        GUILayout.Label($"Скорость: {speedMs:F1} м/с ({speedKmh:F1} км/ч)", normal);
        GUILayout.Label($"Высота ЦМ: {susp.rb.worldCenterOfMass.y:F3} м", normal);
        GUILayout.Space(10);

        GUILayout.Label("АЭРОДИНАМИКА & DRS", header);

        
        GUILayout.Label($"DRS: {(aero.IsDRSActive ? "ON" : "OFF")}", drsStyle);

        GUILayout.Label($"Угол крыла: {aero.CurrentWingAngle:F1}°", normal);
        GUILayout.Label($"Drag (Сопротивление): {aero.CurrentDrag:F0} Н", normal);
        GUILayout.Label($"Downforce (Прижим): {aero.CurrentDownforce:F0} Н", normal);
        GUILayout.Space(10);

        GUILayout.Label("СИСТЕМЫ ПОДВЕСКИ", header);
        GUILayout.Space(5);

        DrawWheelData("FL (Переднее левое)", susp.flDistance, susp.flCompression, susp.flSpringForce, susp.flDamperForce);
        DrawWheelData("FR (Переднее правое)", susp.frDistance, susp.frCompression, susp.frSpringForce, susp.frDamperForce);
        DrawWheelData("RL (Заднее левое)", susp.rlDistance, susp.rlCompression, susp.rlSpringForce, susp.rlDamperForce);
        DrawWheelData("RR (Заднее правое)", susp.rrDistance, susp.rrCompression, susp.rrSpringForce, susp.rrDamperForce);

        GUILayout.EndArea();
    }

    private void DrawWheelData(string name, float dist, float comp, float spring, float damper)
    {
        GUILayout.Label(name, normal);
        GUILayout.Label($"  Дистанция: {dist:F2}м | Сжатие: {comp:F2}м", normal);
        GUILayout.Label($"  Пружина: {spring:F0}Н | Демпфер: {damper:F0}Н", normal);
        GUILayout.Label($"  Total Force: {(spring + damper):F0}Н", normal);
        GUILayout.Space(5);
    }
}