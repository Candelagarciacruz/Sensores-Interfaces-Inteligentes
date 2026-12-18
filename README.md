# Sensores-Interfaces-Inteligentes

En esta práctica se desarrollan dos funcionalidades en Unity utilizando el nuevo **Input System** para aprovechar los sensores de un dispositivo Android:

1. **Lector de sensores en UI:** Mostrar en pantalla en tiempo real los valores de todos los sensores disponibles en el móvil, además de la ubicación GPS y la brújula.
2. **Control de personaje (APK para Android):** Controlar al personaje mediante la orientación, inclinación, ubicación GPS, gestos táctiles y movimiento vertical del dispositivo.

## Entorno y estructura del proyecto

* **Plataforma objetivo:** Android (`ScreenOrientation.LandscapeLeft`)
* **Paquetes principales:** Unity Input System, TextMeshPro
* **Scripts principales (`Assets/Scripts/`):**
  * `SensorReaderUI.cs`: Habilita todos los sensores disponibles (`InputSystem.devices`), GPS (`Input.location`) y brújula (`Input.compass`), y muestra sus lecturas en un `TextMeshProUGUI`.
  * `MobileCharacterController.cs`: Controla la rotación hacia el norte, el movimiento por inclinación, el geofencing GPS, las acciones de ataque y salto, y los parámetros del `Animator`.
* **Personaje:** `Mobile_animal_people_wolf_1` (con `Animator Controller` configurado con un Blend Tree 2D en el estado `Locomotion`).

## Lectura de sensores (`SensorReaderUI.cs`)
Al activarse el objeto (`OnEnable`), habilita automáticamente los sensores disponibles mediante `InputSystem.EnableDevice()` y al desactivarse (`OnDisable`) los deshabilita. Muestra en pantalla:
* `Accelerometer`, `Gyroscope`, `GravitySensor`, `AttitudeSensor`, `LinearAccelerationSensor`, `MagneticFieldSensor`
* Sensores específicos de Android (si el dispositivo los incluye): `LightSensor`, `PressureSensor`, `ProximitySensor`, `HumiditySensor`, `AmbientTemperatureSensor`, `StepCounter`
* Extra: **GPS** (latitud y longitud) y **Brújula** (`trueHeading`).
  
## **Control del personaje (`MobileCharacterController.cs`)**
   * **Brújula:** Rota suavemente (`Quaternion.Slerp`) al personaje para que mire siempre al norte usando `Input.compass.trueHeading`. Mientras solo gira sin inclinarse, se mantiene en `Idle`.
   * **Acelerómetro:** Desplaza al personaje según la inclinación del móvil (con zona muerta de `0.1` y eje Z invertido).
   * **GPS (Geofencing):** Comprueba `Input.location.lastData` frente a un rango válido de latitud y longitud (`minLatitude`, `maxLatitude`, `minLongitude`, `maxLongitude`). Si sale del rango de coordenadas configurado, el personaje se detiene en `Idle` y, tras `5` segundos fuera, pasa a `Death`. Al volver al rango, reinicia en `Idle`.
   * **Acciones de un solo disparo (Triggers):** Tocar la pantalla activa `Attack` (`wave`, levanta una mano) y un golpe vertical activa `Jump` (`jump-up`, levanta las dos manos).

## Animator y animaciones

Parámetros utilizados en el `Animator Controller`:
* `MoveX` (`Float`) y `MoveZ` (`Float`): Controlan el Blend Tree 2D del estado `Locomotion`.
* `isMoving` (`Bool`): Indica si el personaje está en desplazamiento.
* `isDead` (`Bool`): Activa/desactiva el estado `Death` al salir/volver del rango GPS.
* `Attack` (`Trigger`) y `Jump` (`Trigger`): Transiciones desde `Any State` con retorno automático a `Locomotion`.

| Inclinación / Acción | Animación |
| :--- | :--- |
| Plano (dentro de la zona muerta) | `Idle` |
| Hacia delante | `RunForward` |
| Hacia atrás | `RunBackward` |
| Hacia la izquierda | `RunLeft` |
| Hacia la derecha | `RunRight` |
| Adelante + izquierda | `RunForwardLeft` |
| Adelante + derecha | `RunForwardRight` |
| Toque en pantalla | `Attack` |
| Golpe vertical hacia arriba | `Jump` |
| Fuera de rango GPS (> 5 s) | `Death` |

## Resultados APK
<img width="2340" height="1080" alt="1000094284 (1) (1)" src="https://github.com/user-attachments/assets/6c96e04a-b809-49e4-9c5b-48e1c0d0dc9c" />

## Medidas de sensores

Valores capturados en la pantalla del dispositivo con `SensorReaderUI.cs` en reposo:

| Sensor | Valor registrado |
| :--- | :--- |
| **Accelerometer** | `(-0.02, 0.02, -0.99)` |
| **Gyroscope** | `(0.00, 0.00, 0.00)` |
| **Gravity** | `(-0.02, 0.02, -1.00)` |
| **Attitude** | `(0.01, 0.00, 0.71, -0.71)` |
| **Linear Accel** | `(0.00, 0.00, 0.00)` *(pico de `1.40` en Z al saltar)* |
| **Magnetic Field (µT)** | `(-15.81, -43.02, -37.02)` |
| **Light (lux)** | `56.0` |
| **Pressure (hPa)** | `1016.7` |
| **Proximity (cm)** | `5.0` |
| **Steps** | `0` |
| **GPS (Lat, Lon)** | `28.461580, -16.257500` |
| **Brújula (TrueHeading)** | `246.1°` |

*Candela García Cruz*
