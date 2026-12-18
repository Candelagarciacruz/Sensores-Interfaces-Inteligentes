using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Animator))]
public class MobileCharacterController : MonoBehaviour {
    [Header("Movimiento y Brújula")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSmoothness = 5f;
    [SerializeField] private float deadZone = 0.1f;
    
    [Header("Ajuste de Ejes (Acelerómetro)")]
    [SerializeField] private bool invertX = false;
    [SerializeField] private bool invertZ = true;

    [Header("Salto (Golpe vertical)")]
    [SerializeField] private float jumpAccelerationThreshold = 1.8f;
    [SerializeField] private float jumpCooldown = 0.8f;
    private float lastJumpTime;

    [Header("Geofencing (Rango GPS)")]
    // Coordenadas aproximadas de mi casa (Santa Cruz).
    [SerializeField] private double minLatitude = 28.45956;
    [SerializeField] private double maxLatitude = 28.46356;
    [SerializeField] private double minLongitude = -16.25956;
    [SerializeField] private double maxLongitude = -16.25556;
    [SerializeField] private float maxOutOfBoundsSeconds = 5f;

    private Animator animator;
    private float outOfBoundsTimer = 0f;
    private bool isDead = false;
    private bool gpsReady = false;

    private void Awake() {
        animator = GetComponent<Animator>();
        // Forzar orientación horizontal izquierda.
        Screen.orientation = ScreenOrientation.LandscapeLeft;
    }

    private IEnumerator Start() {
        #if UNITY_ANDROID
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.FineLocation)) {
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.FineLocation);
            yield return new WaitForSeconds(1f);
        }
        #endif

        // Habilitar sensores del nuevo Input System.
        if (Accelerometer.current != null) InputSystem.EnableDevice(Accelerometer.current);
        if (LinearAccelerationSensor.current != null) InputSystem.EnableDevice(LinearAccelerationSensor.current);
        if (Touchscreen.current != null) InputSystem.EnableDevice(Touchscreen.current);

        // Iniciar GPS y Brújula.
        Input.compass.enabled = true;
        if (Input.location.isEnabledByUser) {
            Input.location.Start(1f, 0.5f); // precisión 1m, actualización cada 0.5m
            int maxWait = 15;
            while (Input.location.status == LocationServiceStatus.Initializing && maxWait > 0) {
                yield return new WaitForSeconds(1);
                maxWait--;
            }
            if (Input.location.status == LocationServiceStatus.Running) {
                gpsReady = true;
            }
        }
    }

    private void OnDestroy() {
        if (Accelerometer.current != null) InputSystem.DisableDevice(Accelerometer.current);
        if (LinearAccelerationSensor.current != null) InputSystem.DisableDevice(LinearAccelerationSensor.current);
        Input.location.Stop();
        Input.compass.enabled = false;
    }

    private void Update() {
        // Comprobar rango GPS.
        if (gpsReady && !CheckGpsBounds()) {
            HandleOutOfBounds();
            return; // Detiene movimiento y acciones
        }
        else if (isDead) {
            // Al volver al rango, reinicia en Idle.
            isDead = false;
            outOfBoundsTimer = 0f;
            animator.SetBool("isDead", false);
        }

        // Rotar siempre hacia el norte (suavizado con Slerp).
        UpdateNorthOrientation();
        // Desplazamiento por inclinación (Acelerómetro).
        UpdateMovement();
        // Acciones de un solo disparo (Attack y Jump).
        UpdateActions();
    }

    private bool CheckGpsBounds() {
        double lat = Input.location.lastData.latitude;
        double lon = Input.location.lastData.longitude;

        return lat >= minLatitude && lat <= maxLatitude &&
               lon >= minLongitude && lon <= maxLongitude;
    }

    private void HandleOutOfBounds() {
        // Detener personaje y poner en Idle.
        animator.SetFloat("MoveX", 0f);
        animator.SetFloat("MoveZ", 0f);
        animator.SetBool("isMoving", false);

        outOfBoundsTimer += Time.deltaTime;
        if (outOfBoundsTimer >= maxOutOfBoundsSeconds && !isDead) {
            isDead = true;
            animator.SetBool("isDead", true);
        }
    }

    private void UpdateNorthOrientation() {
        if (!Input.compass.enabled) return;

        // trueHeading da los grados respecto al norte magnético/geográfico (0-360).
        float heading = Input.compass.trueHeading;
        Quaternion targetRotation = Quaternion.Euler(0f, -heading, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationSmoothness);
    }

    private void UpdateMovement() {
        if (Accelerometer.current == null) return;

        Vector3 accel = Accelerometer.current.acceleration.ReadValue();

        float rawX = invertX ? -accel.x : accel.x;
        float rawZ = invertZ ? -accel.y : accel.y;

        // Eje X: inclinación lateral
        float moveX = Mathf.Abs(rawX) < deadZone ? 0f : rawX;
        // Eje Z del personaje: inclinación adelante/atrás (eje Y de pantalla en LandscapeLeft).
        float moveZ = Mathf.Abs(rawZ) < deadZone ? 0f : rawZ;

        Vector3 moveDir = new Vector3(moveX, 0f, moveZ);
        if (moveDir.magnitude > 1f) { moveDir.Normalize(); }

        // Desplazamiento relativo a la orientación del personaje (que mira al norte).
        transform.Translate(moveDir * moveSpeed * Time.deltaTime, Space.Self);

        // Usar los valores ya normalizados para el Animator.
        animator.SetFloat("MoveX", moveDir.x);
        animator.SetFloat("MoveZ", moveDir.z);
        animator.SetBool("isMoving", moveDir.sqrMagnitude > 0.001f);
    }

    private void UpdateActions() {
        // Attack: al tocar la pantalla.
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) {
            animator.SetTrigger("Attack");
        }

        // Jump: pico brusco en el eje vertical del dispositivo (eje Z cuando está horizontal).
        if (Time.time - lastJumpTime > jumpCooldown) {
            float verticalPeak = 0f;
            if (LinearAccelerationSensor.current != null && LinearAccelerationSensor.current.enabled) {
                verticalPeak = Mathf.Abs(LinearAccelerationSensor.current.acceleration.ReadValue().z);
            }
            else if (Accelerometer.current != null) {
                // Alternativa restando 1G de gravedad en eje Z.
                verticalPeak = Mathf.Abs(Accelerometer.current.acceleration.ReadValue().z + 1f);
            }

            if (verticalPeak > jumpAccelerationThreshold) {
                animator.SetTrigger("Jump");
                lastJumpTime = Time.time;
            }
        }
    }
}
