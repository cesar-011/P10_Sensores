using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.InputSystem;

public class SensorMonitorUI : MonoBehaviour
{
    [Header("Referencias UI")]
    [SerializeField] private TextMeshProUGUI textoSensores;

    private readonly StringBuilder sb = new StringBuilder();

    private void Start()
    {
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            Permission.RequestUserPermission(Permission.FineLocation);
        }

        Input.location.Start(1f, 0.1f);
        Input.compass.enabled = true;

        HabilitarDispositivo(Accelerometer.current);
        HabilitarDispositivo(UnityEngine.InputSystem.Gyroscope.current);
        HabilitarDispositivo(GravitySensor.current);
        HabilitarDispositivo(AttitudeSensor.current);
        HabilitarDispositivo(LinearAccelerationSensor.current);
        HabilitarDispositivo(MagneticFieldSensor.current);
        HabilitarDispositivo(LightSensor.current);
        HabilitarDispositivo(PressureSensor.current);
        HabilitarDispositivo(ProximitySensor.current);
        HabilitarDispositivo(HumiditySensor.current);
        HabilitarDispositivo(AmbientTemperatureSensor.current);
        HabilitarDispositivo(StepCounter.current);
    }

    private void Update()
    {
        if (textoSensores == null) return;

        sb.Clear();
        sb.AppendLine("<b>LECTURA DE SENSORES DEL DISPOSITIVO</b>\n");

        // 1. Accelerometer
        if (Accelerometer.current != null && Accelerometer.current.enabled)
            sb.AppendLine($"<b>Accelerometer:</b> {Accelerometer.current.acceleration.ReadValue():F3} m/s²");
        else
            sb.AppendLine("<b>Accelerometer:</b> No disponible");

        // 2. Gyroscope
        var gyro = UnityEngine.InputSystem.Gyroscope.current;
        if (gyro != null && gyro.enabled)
            sb.AppendLine($"<b>Gyroscope:</b> {gyro.angularVelocity.ReadValue():F3} rad/s");
        else
            sb.AppendLine("<b>Gyroscope:</b> No disponible");

        // 3. GravitySensor
        if (GravitySensor.current != null && GravitySensor.current.enabled)
            sb.AppendLine($"<b>GravitySensor:</b> {GravitySensor.current.gravity.ReadValue():F3} m/s²");
        else
            sb.AppendLine("<b>GravitySensor:</b> No disponible");

        // 4. AttitudeSensor
        if (AttitudeSensor.current != null && AttitudeSensor.current.enabled)
            sb.AppendLine($"<b>AttitudeSensor:</b> {AttitudeSensor.current.attitude.ReadValue().eulerAngles:F1}°");
        else
            sb.AppendLine("<b>AttitudeSensor:</b> No disponible");

        // 5. LinearAccelerationSensor
        if (LinearAccelerationSensor.current != null && LinearAccelerationSensor.current.enabled)
            sb.AppendLine($"<b>LinearAcceleration:</b> {LinearAccelerationSensor.current.acceleration.ReadValue():F3} m/s²");
        else
            sb.AppendLine("<b>LinearAcceleration:</b> No disponible");

        // 6. MagneticFieldSensor
        if (MagneticFieldSensor.current != null && MagneticFieldSensor.current.enabled)
            sb.AppendLine($"<b>MagneticFieldSensor:</b> {MagneticFieldSensor.current.magneticField.ReadValue():F2} µT");
        else
            sb.AppendLine("<b>MagneticFieldSensor:</b> No disponible");

        // 7. LightSensor (Android)
        if (LightSensor.current != null && LightSensor.current.enabled)
            sb.AppendLine($"<b>LightSensor:</b> {LightSensor.current.lightLevel.ReadValue():F1} lux");
        else
            sb.AppendLine("<b>LightSensor:</b> No disponible");

        // 8. PressureSensor (Android)
        if (PressureSensor.current != null && PressureSensor.current.enabled)
            sb.AppendLine($"<b>PressureSensor:</b> {PressureSensor.current.atmosphericPressure.ReadValue():F2} hPa");
        else
            sb.AppendLine("<b>PressureSensor:</b> No disponible");

        // 9. ProximitySensor (Android)
        if (ProximitySensor.current != null && ProximitySensor.current.enabled)
            sb.AppendLine($"<b>ProximitySensor:</b> {ProximitySensor.current.distance.ReadValue():F1} cm");
        else
            sb.AppendLine("<b>ProximitySensor:</b> No disponible");

        // 10. HumiditySensor (Android)
        if (HumiditySensor.current != null && HumiditySensor.current.enabled)
            sb.AppendLine($"<b>HumiditySensor:</b> {HumiditySensor.current.relativeHumidity.ReadValue():F1} %");
        else
            sb.AppendLine("<b>HumiditySensor:</b> No disponible");

        // 11. AmbientTemperatureSensor (Android)
        if (AmbientTemperatureSensor.current != null && AmbientTemperatureSensor.current.enabled)
            sb.AppendLine($"<b>AmbientTemperature:</b> {AmbientTemperatureSensor.current.ambientTemperature.ReadValue():F1} °C");
        else
            sb.AppendLine("<b>AmbientTemperature:</b> No disponible");

        // 12. StepCounter (Android)
        if (StepCounter.current != null && StepCounter.current.enabled)
            sb.AppendLine($"<b>StepCounter:</b> {StepCounter.current.stepCounter.ReadValue()} pasos");
        else
            sb.AppendLine("<b>StepCounter:</b> No disponible");

        // Extra: GPS y Brújula para verificación
        sb.AppendLine("\n<b>UBICACIÓN Y BRÚJULA</b>");
        sb.AppendLine($"<b>Brújula (trueHeading):</b> {Input.compass.trueHeading:F1}°");
        if (Input.location.status == LocationServiceStatus.Running)
        {
            var data = Input.location.lastData;
            sb.AppendLine($"<b>GPS:</b> Lat {data.latitude:F6}, Lon {data.longitude:F6}, Alt {data.altitude:F1} m");
        }
        else
        {
            sb.AppendLine($"<b>GPS Estado:</b> {Input.location.status}");
        }

        textoSensores.text = sb.ToString();
    }

    private void OnDisable()
    {
        DeshabilitarDispositivo(Accelerometer.current);
        DeshabilitarDispositivo(UnityEngine.InputSystem.Gyroscope.current);
        DeshabilitarDispositivo(GravitySensor.current);
        DeshabilitarDispositivo(AttitudeSensor.current);
        DeshabilitarDispositivo(LinearAccelerationSensor.current);
        DeshabilitarDispositivo(MagneticFieldSensor.current);
        DeshabilitarDispositivo(LightSensor.current);
        DeshabilitarDispositivo(PressureSensor.current);
        DeshabilitarDispositivo(ProximitySensor.current);
        DeshabilitarDispositivo(HumiditySensor.current);
        DeshabilitarDispositivo(AmbientTemperatureSensor.current);
        DeshabilitarDispositivo(StepCounter.current);

        Input.compass.enabled = false;
        Input.location.Stop();
    }

    private void HabilitarDispositivo(InputDevice dispositivo)
    {
        if (dispositivo != null && !dispositivo.enabled)
            InputSystem.EnableDevice(dispositivo);
    }

    private void DeshabilitarDispositivo(InputDevice dispositivo)
    {
        if (dispositivo != null && dispositivo.enabled)
            InputSystem.DisableDevice(dispositivo);
    }
}