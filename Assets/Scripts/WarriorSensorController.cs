using TMPro;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Animator))]
public class WarriorSensorController : MonoBehaviour
{
    [Header("1. Brújula y Rotación hacia el Norte")]
    [Tooltip("Velocidad de interpolación Slerp para girar suavemente hacia el norte.")]
    [SerializeField] private float velocidadRotacion = 5f;
    [Tooltip("Ajuste en grados si el dispositivo requiere compensación adicional de orientación.")]
    [SerializeField] private float offsetBrujula = 0f;

    [Header("2. Movimiento por Acelerómetro")]
    [Tooltip("Velocidad máxima de desplazamiento proporcional a la inclinación.")]
    [SerializeField] private float velocidadMovimiento = 6f;
    [Tooltip("Zona muerta para ignorar pequeñas vibraciones (< 0.1).")]
    [SerializeField] private float zonaMuerta = 0.1f;

    [Header("3. Rango GPS Permitido (Geocerca)")]
    [SerializeField] private float latitudMin = 28.480000f;
    [SerializeField] private float latitudMax = 28.485000f;
    [SerializeField] private float longitudMin = -16.325000f;
    [SerializeField] private float longitudMax = -16.318000f;
    [Tooltip("Segundos fuera del rango GPS antes de reproducir Death (X segundos).")]
    [SerializeField] private float segundosFueraParaMorir = 5f;
    [Tooltip("Activar en el Inspector para simular salir del rango GPS sin desplazarse.")]
    [SerializeField] private bool simularFueraDeRango = false;

    [Header("4. Salto por Golpe Vertical")]
    [Tooltip("Umbral de aceleración vertical brusca (en g) para activar Jump.")]
    [SerializeField] private float umbralGolpeSalto = 1.8f;
    [SerializeField] private float cooldownSalto = 0.8f;

    [Header("5. UI de Depuración (Opcional)")]
    [SerializeField] private TextMeshProUGUI textoDepuracion;

    private Animator animator;
    private string estadoLocomocionActual = "";
    private float tiempoFueraDeRango = 0f;
    private bool estaMuerto = false;
    private float ultimoTiempoSalto = -10f;
    private Vector3 aceleracionAnterior;
    private bool primeraLecturaAccel = true;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void Start()
    {
        // Forzar orientación en horizontal izquierda (lado izquierdo en vertical abajo)
        Screen.orientation = ScreenOrientation.LandscapeLeft;

        // Solicitar permiso de ubicación en Android
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            Permission.RequestUserPermission(Permission.FineLocation);
        }

        // Activar GPS y brújula
        Input.location.Start(1f, 0.1f);
        Input.compass.enabled = true;

        // Habilitar acelerómetro del nuevo Input System
        if (Accelerometer.current != null && !Accelerometer.current.enabled)
        {
            InputSystem.EnableDevice(Accelerometer.current);
        }
    }

    private void Update()
    {
        // 1. Mantener siempre la mirada hacia el norte mediante Quaternion.Slerp
        ActualizarOrientacionNorte();

        // 2. Comprobar si estamos dentro del rango válido de latitud y longitud
        bool dentroDeRango = VerificarRangoGPS(out float latActual, out float lonActual);

        if (!dentroDeRango)
        {
            GestionarFueraDeRango(latActual, lonActual);
            return;
        }

        // Si acabamos de volver al rango válido, reiniciar estado en Idle
        if (tiempoFueraDeRango > 0f || estaMuerto)
        {
            tiempoFueraDeRango = 0f;
            estaMuerto = false;
            animator.SetBool("IsDead", false);
            CambiarEstadoLocomocion("Idle");
        }

        // 3. Procesar movimiento proporcional con el acelerómetro
        Vector3 accel = LeerAcelerometro();
        ProcesarMovimientoYAnimacion(accel);

        // 4. Procesar Attack (toque en pantalla) y Jump (golpe vertical hacia arriba)
        ProcesarAtaqueYSalto(accel);

        // 5. Actualizar HUD informativo
        ActualizarUIDepuracion(latActual, lonActual, true, accel);
    }

    private void ActualizarOrientacionNorte()
    {
        if (!Input.compass.enabled) return;

        // trueHeading indica los grados respecto al norte real; invertimos el signo
        // para que al girar el usuario sobre sí mismo, el personaje compense el giro y siga mirando al norte.
        float rumboNorte = Input.compass.trueHeading;
        Quaternion rotacionObjetivo = Quaternion.Euler(0f, -rumboNorte + offsetBrujula, 0f);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            rotacionObjetivo,
            velocidadRotacion * Time.deltaTime
        );
    }

    private bool VerificarRangoGPS(out float lat, out float lon)
    {
        lat = 0f;
        lon = 0f;

        if (simularFueraDeRango)
            return false;

        // Si el GPS aún está inicializando en interiores, permitimos operar hasta que fije posición
        if (Input.location.status != LocationServiceStatus.Running)
            return true;

        lat = Input.location.lastData.latitude;
        lon = Input.location.lastData.longitude;

        return lat >= latitudMin && lat <= latitudMax &&
               lon >= longitudMin && lon <= longitudMax;
    }

    private void GestionarFueraDeRango(float lat, float lon)
    {
        // Se ignora el acelerómetro y se detiene el desplazamiento
        tiempoFueraDeRango += Time.deltaTime;

        if (tiempoFueraDeRango >= segundosFueraParaMorir)
        {
            if (!estaMuerto)
            {
                estaMuerto = true;
                animator.SetBool("IsDead", true);
                estadoLocomocionActual = "Death";
            }
        }
        else
        {
            estaMuerto = false;
            animator.SetBool("IsDead", false);
            CambiarEstadoLocomocion("Idle");
        }

        ActualizarUIDepuracion(lat, lon, false, Vector3.zero);
    }

    private Vector3 LeerAcelerometro()
    {
        if (Accelerometer.current == null || !Accelerometer.current.enabled)
            return Vector3.zero;

        return Accelerometer.current.acceleration.ReadValue();
    }

    private void ProcesarMovimientoYAnimacion(Vector3 accel)
    {
        // Eje x: inclinación lateral (izquierda/derecha)
        // Eje z invertido: inclinación adelante/atrás
        float rawX = accel.x;
        float rawZ = -accel.z;

        // Aplicar zona muerta (< 0.1)
        float moveX = Mathf.Abs(rawX) < zonaMuerta ? 0f : rawX;
        float moveZ = Mathf.Abs(rawZ) < zonaMuerta ? 0f : rawZ;

        // Desplazamiento en espacio global (Space.World) para que se mueva lateralmente
        // o hacia delante/atrás sin alterar su rotación orientada al norte
        Vector3 desplazamiento = new Vector3(moveX, 0f, moveZ) * (velocidadMovimiento * Time.deltaTime);
        transform.Translate(desplazamiento, Space.World);

        // Seleccionar animación exacta según la tabla de inclinación
        string estadoObjetivo = DeterminarAnimacionPorInclinacion(moveX, moveZ);
        CambiarEstadoLocomocion(estadoObjetivo);
    }

    private string DeterminarAnimacionPorInclinacion(float moveX, float moveZ)
    {
        bool hayX = Mathf.Abs(moveX) > 0f;
        bool hayZ = Mathf.Abs(moveZ) > 0f;

        if (!hayX && !hayZ)
            return "Idle";

        if (moveZ > 0f)
        {
            if (moveX < 0f) return "RunForwardLeft";
            if (moveX > 0f) return "RunForwardRight";
            return "RunForward";
        }

        if (moveZ < 0f)
        {
            return "RunBackward";
        }

        // moveZ == 0 y hay movimiento lateral puro
        return moveX < 0f ? "RunLeft" : "RunRight";
    }

    private void CambiarEstadoLocomocion(string nuevoEstado)
    {
        if (estaMuerto || estadoLocomocionActual == nuevoEstado)
            return;

        // No interrumpir Attack ni Jump mientras se están reproduciendo
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        if ((info.IsName("Attack") || info.IsName("Jump")) && info.normalizedTime < 0.9f)
            return;

        estadoLocomocionActual = nuevoEstado;
        animator.CrossFadeInFixedTime(nuevoEstado, 0.15f);
    }

    private void ProcesarAtaqueYSalto(Vector3 accel)
    {
        // Attack: al tocar la pantalla (nuevo Input System o fallback clásico)
        bool toqueDetectado =
          (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) ||
          (Input.touchCount > 0 && Input.GetTouch(0).phase == UnityEngine.TouchPhase.Began);

        if (toqueDetectado)
        {
            animator.SetTrigger("Attack");
        }

        // Jump: pico brusco de aceleración vertical ("golpe" hacia arriba con el móvil)
        if (primeraLecturaAccel)
        {
            aceleracionAnterior = accel;
            primeraLecturaAccel = false;
            return;
        }

        // En LandscapeLeft el eje X de pantalla apunta hacia arriba; evaluamos el pico brusco vertical
        float picoVertical = Mathf.Abs(accel.x - aceleracionAnterior.x);
        aceleracionAnterior = accel;

        if (picoVertical >= umbralGolpeSalto && Time.time - ultimoTiempoSalto >= cooldownSalto)
        {
            ultimoTiempoSalto = Time.time;
            animator.SetTrigger("Jump");
        }
    }

    private void ActualizarUIDepuracion(float lat, float lon, bool enRango, Vector3 accel)
    {
        if (textoDepuracion == null) return;

        textoDepuracion.text =
            $"Norte (trueHeading): {Input.compass.trueHeading:F1}°\n" +
            $"GPS ({Input.location.status}): {lat:F6}, {lon:F6}\n" +
            $"En rango: {(enRango ? "SÍ" : $"NO ({tiempoFueraDeRango:F1}s / {segundosFueraParaMorir}s)")}\n" +
            $"Accel (X, Z): ({accel.x:F2}, {accel.z:F2}) | Estado: {estadoLocomocionActual}";
    }

    private void OnDisable()
    {
        if (Accelerometer.current != null && Accelerometer.current.enabled)
            InputSystem.DisableDevice(Accelerometer.current);

        Input.compass.enabled = false;
        Input.location.Stop();
    }
}