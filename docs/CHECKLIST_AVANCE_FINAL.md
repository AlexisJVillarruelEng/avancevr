# TalentAR: checklist de lo que falta para la versión final

Comparación entre la exposición final (`TalentAR_Exposicion_Final_ESAN.pdf`, 16 diapositivas) y el repo `avancevr` (`main` @ `834bb26`, revisado el 15/12/2026).

Leyenda: `[x]` ya está en el repo · `[~]` existe pero no cumple el plan · `[ ]` falta.

---

## 0. Lo que hay hoy en el repo

| Pieza | Estado |
|---|---|
| Proyecto Unity 6000.5.9f1 + URP + Input System | `[x]` |
| Vuforia 11.4.4 en `Packages/manifest.json` (tgz vía Git LFS) | `[x]` (hay que tener `git lfs` para que se descargue, ver §1) |
| Base de datos Vuforia `avanceproy` con **1** target `qr-code` de **10 cm** | `[~]` el plan pide **3 targets de 15 cm** |
| Escena `Assets/Diego/Scenes/RecolectorAR.unity` (ARCamera + ImageTarget) | `[~]` |
| `RecolectorController.cs` (Pac-Man simplificado: 12 monedas, 4 obstáculos, 90 s, teclado o inclinación) | `[~]` es la versión del avance 1/2 |
| `DiagnosticoQR.cs` (muestra el estado del tracking) | `[x]` (útil para depurar) |
| Lógica pura `Recolector.Core` + tests xUnit en `Diego/` (fuera de Unity) | `[x]` |
| Rama `gustavo-laberinto` | **no tiene código del laberinto**: está detrás de `main` y borraría Vuforia si se mergea. No mergear. |

**Ninguno de los 10 scripts de la diapositiva 10 existe todavía** (`QRMazeAnchor`, `BoardTilt`, `MazeGameManager`, `MazeGenerator`, `BallController`, `PacmanGame`, `CollapseGame`, `StartScreen`, `Leaderboard`, `Celebration`).

---

## 1. Configuración del proyecto (hacer primero)

- [ ] **Git LFS**: cada integrante corre `git lfs install` antes de clonar (o `git lfs pull` si ya clonó). Sin eso `Packages/com.ptc.vuforia.engine-11.4.4.tgz` es un puntero de 134 bytes y Unity no puede importar Vuforia.
- [ ] **Licencia de Vuforia**: no hay `VuforiaConfiguration` con App License Key en el repo. Crear la key en developer.vuforia.com → *Plan & Licenses* → pegarla en `Window > Vuforia Configuration`. Decidir si se sube al repo (es una key de desarrollo; si el repo es público, mejor documentar cómo ponerla y no subirla).
- [ ] `Player Settings`: `productName` = `TalentAR`, `companyName` = `ESAN`, `applicationIdentifier` Android = `pe.edu.esan.talentar` (hoy dicen `My project` / `com.UnityTechnologies...`).
- [ ] Android: Min SDK 26 ya está; poner **IL2CPP + ARM64**, permiso de cámara, orientación **auto-rotación** (el plan dice UI vertical y horizontal).
- [ ] `Build Settings`: hoy solo incluye `SampleScene`. Dejar **una sola escena** `Assets/TalentAR/Scenes/TalentAR.unity` (la UI se crea por código, §6) y quitar `SampleScene`.
- [ ] Ordenar carpetas: `Assets/TalentAR/{Scripts,Scenes,Prefabs,Materials,Textures}`. Mover lo de `Assets/Diego/` que se reutilice y borrar `Assets/TutorialInfo` y `Readme.asset`.
- [ ] Física: `Fixed Timestep` 0.02 (o 0.0166), y en `Physics` dejar gravedad por defecto (la gravedad del tablero la aplica `BoardTilt`, §3).
- [ ] Prueba en PC con webcam (Etapa 4 del plan): en `Vuforia Configuration > Webcam` elegir la cámara del PC para jugar en el Editor.

---

## 2. Marcadores QR y base de datos de Vuforia (Entrada)

**Ya generado en este repo** (`Tools/qr/`):

- `Tools/qr/generar_qr.py`: Python con `qrcode` + `Pillow`, igual que la diapositiva 5. Reproducible (semillas fijas).
- `Tools/qr/out/laberinto_150mm_300dpi.png`, `pacman_150mm_300dpi.png`, `colapso_150mm_300dpi.png`: hojas de **150 × 150 mm** a 300 dpi para imprimir.
- `Tools/qr/out/*_vuforia.jpg`: las mismas hojas a 1200 px (< 2 MB) para subirlas al Target Manager.
- `Tools/qr/out/TalentAR_hojas_QR_A4.pdf`: 3 páginas A4 con línea de corte.
- Contenido de cada QR: `TALENTAR:LABERINTO:v1`, `TALENTAR:PACMAN:v1`, `TALENTAR:COLAPSO:v1` (solo identifica la hoja; Vuforia rastrea la hoja completa como Image Target).
- Cada hoja tiene un fondo irregular distinto (laberinto DFS, mapa Pac-Man con fantasmas, triángulos y anillos de Colapso) y un triángulo negro en una esquina para que no sea simétrica: eso da más puntos de rastreo, como pide la referencia [10].

**Pasos que faltan (el `.dat` solo lo genera la web de Vuforia, no se puede hacer local):**

- [ ] developer.vuforia.com → *Target Manager* → **Add Database** `TalentAR` (tipo *Device*).
- [ ] **Add Target** × 3: tipo *Single Image*, subir `laberinto_vuforia.jpg`, `pacman_vuforia.jpg`, `colapso_vuforia.jpg`, **width = 0.15** (metros, porque la escena trabaja en metros) y nombres exactos `TalentAR_Laberinto`, `TalentAR_Pacman`, `TalentAR_Colapso`.
- [ ] Revisar el **rating**: cada target debe tener 4-5 estrellas. Si alguno sale con menos, cambiar la `seed` en `generar_qr.py`, regenerar y volver a subir.
- [ ] *Download Database* → *Unity Editor* → importar el `.unitypackage`. Debe crear `Assets/StreamingAssets/Vuforia/TalentAR.xml` + `TalentAR.dat`.
- [ ] Borrar la base vieja `avanceproy.xml/.dat` y su textura en `Assets/Editor/Vuforia/ImageTargetTextures/avanceproy/` cuando la escena nueva ya no la use.
- [ ] Imprimir el PDF **al 100 %** (sin "ajustar a página"), medir que el lado mida 150 mm, pegar sobre cartón o plastificar en **mate** (el plan pide sin brillos ni pliegues).
- [ ] En la escena: 3 `ImageTarget` (uno por hoja) con *Database* = `TalentAR`, `Width` = 0.15.
- [ ] `Vuforia Configuration`: **World Center Mode = SPECIFIC_TARGET** (diap. 8). El target "centro del mundo" se asigna en tiempo de ejecución al QR del juego elegido (§3, `QRMazeAnchor`).
- [ ] Activar **Extended Tracking / Device Pose Observer** para que la escena no salte al moverse la hoja.

---

## 3. Entrada: `QRMazeAnchor.cs` y `BoardTilt.cs`

### `QRMazeAnchor.cs`: "registra los 3 QR y filtra el válido"
- [ ] Al iniciar la app registra los 3 `ImageTargetBehaviour` (por referencia o buscando por `TargetName`).
- [ ] Recibe del `MazeGameManager` el juego elegido (`Laberinto | Pacman | Colapso`) y **solo acepta el QR de ese juego**. Si la cámara ve otro QR, lo ignora y muestra "Esta no es la hoja de Pac-Man".
- [ ] Al detectar el QR correcto: hace que el contenedor del minijuego sea hijo del target (o copia su pose), y fija ese target como origen del mundo (SPECIFIC_TARGET).
- [ ] Emite eventos `OnAnchorFound` / `OnAnchorLost` usando `ObserverBehaviour.OnTargetStatusChanged`. Cuenta como encontrado si `Status` es `TRACKED` o `EXTENDED_TRACKED`, y además `StatusInfo == NORMAL`.
- [ ] *Debounce*: considerarlo "perdido" solo si pasan más de 0.3 s sin tracking (evita pausas por parpadeo).
- [ ] Escalar el contenido del juego para que ocupe los 15 cm de la hoja (el tablero 3D debe medir ≤ 0.15 u de lado o usar un `scale` en el root).

### `BoardTilt.cs`: "gravedad en el tablero y calibración"
- [ ] Calcula la gravedad proyectada en el plano de la hoja: `g = Vector3.ProjectOnPlane(Vector3.down, board.up)`. En coordenadas locales `gx = Dot(g, board.right)`, `gz = Dot(g, board.forward)`. Cumple `|pendiente| = sen θ` (diap. 8).
- [ ] **Zona muerta de 3°**: si `sen θ < sin(3°) ≈ 0.052` → `(0,0)`.
- [ ] **Suavizado**: `filtrado = Vector2.Lerp(filtrado, crudo, 1 - exp(-k·dt))` con `k ≈ 10` (o un filtro paso bajo equivalente).
- [ ] **Calibración**: botón "Calibrar" que guarda la inclinación actual como cero (`offset`), porque el celular nunca está perfectamente horizontal. Guardar en `PlayerPrefs`.
- [ ] Ojo: "abajo" es la gravedad **del mundo real**. Con World Center en el target, Vuforia mueve la cámara y no la hoja; usar el vector gravedad del dispositivo (`Input.acceleration` / `UnityEngine.InputSystem.Accelerometer` llevado a coordenadas de mundo con la pose de la ARCamera). Alternativa: usar `Vector3.down` de una escena con *World Center = DEVICE*. **Probar en el celular** cuál de las dos da la inclinación correcta.
- [ ] Modo PC/Editor: si no hay acelerómetro, flechas o WASD simulan la inclinación (como hace hoy `RecolectorController`).
- [ ] Expone `Vector2 Tilt` (rango −1..1) para que lo lean los 3 minijuegos.

---

## 4. Orquestador: `MazeGameManager.cs`

- [ ] Máquina de estados: `Login → Menu → EsperandoQR → Calibrando → Jugando → Pausado → NivelCompletado → Resultado → Leaderboard`.
- [ ] Recibe del menú el juego elegido, activa ese minijuego y desactiva los otros dos.
- [ ] **Pausa si se pierde el QR**: en `OnAnchorLost` pone `Time.timeScale = 0` (o congela los Rigidbody y el cronómetro) y muestra "Vuelve a enfocar la hoja". Reanuda en `OnAnchorFound` tras una cuenta 3-2-1.
- [ ] **2 niveles por intento** (Laberinto y Colapso): fácil y luego difícil. La nota del intento es el promedio de los 2 niveles (decidirlo y documentarlo; ver la duda 3).
- [ ] **2 intentos por juego**, cuenta el mejor. Al llegar a 2, el botón JUGAR queda deshabilitado.
- [ ] **Abandonar vale 0**: "Retroceder" a mitad de partida pide confirmación y registra 0 en ese intento.
- [ ] Al terminar llama a `Leaderboard.RegistrarIntento(...)`, a `Celebration.Mostrar(nota)` y a la pantalla de Resultado.
- [ ] Botón "Nuevo laberinto" (visible en la diap. 13): solo para depurar o para el evaluador. Decidir si sale en el build final.

---

## 5. Minijuegos

### 5.1 Laberinto: `MazeGenerator.cs` + `BallController.cs` (mide planificación espacial)
- [ ] `MazeGenerator`: DFS con backtracking iterativo (pila, no recursión) [12]. Niveles **10 × 7** (fácil) y **18 × 12** (difícil). Semilla aleatoria por intento.
- [ ] Construir piso + paredes con cubos (o un mesh combinado para rendimiento en Android); material de pared azul/lila (diap. 9).
- [ ] Inicio en la esquina inferior izquierda (bola amarilla) y meta verde en la esquina superior derecha (coincide con la hoja impresa).
- [ ] Calcular el **camino más corto con BFS** desde el inicio hasta la meta → `celdasCamino`.
- [ ] `tiempoIdeal = celdasCamino / 1.5 + 3` s (diap. 12).
- [ ] `BallController`: `Rigidbody` en la bola, `CollisionDetectionMode.ContinuousDynamic`, `interpolation = Interpolate`, en `FixedUpdate`: `AddForce(new Vector3(gx, 0, gz) * 40f)` en espacio **local** del tablero, y limitar `velocity` a **6 u/s** (diap. 8). Ajustar a escala si el tablero mide 0.15 m (fuerza y velocidad deben escalar igual).
- [ ] Trigger en la meta → nivel completado. Al pasar a difícil, regenerar el laberinto y recolocar la bola.
- [ ] Nota: `100 × min(1, ideal / tiempo)` por nivel.
- [ ] HUD: "Laberinto · Fácil (1/2) · 12.3 s".

### 5.2 Pac-Man: `PacmanGame.cs` (mide decisión bajo presión)
Hoy existe `RecolectorController` + `Recolector.Core` (12 monedas, 4 obstáculos, movimiento libre). **Hay que reescribirlo** para el plan:
- [ ] Mapa en grilla definido en un `string[]` (cada carácter es una celda: pared, bolita, power-pellet, casa de fantasmas), con **183 bolitas** exactas (diap. 9). Diseñar un mapa **original**, no el del Pac-Man de arcade.
- [ ] Pac-Man movido por la inclinación (`BoardTilt.Tilt`), snap a la grilla (gira solo en intersecciones) o con física y paredes con collider. Decidir cuál (ver la duda 4).
- [ ] **4 fantasmas que persiguen**: IA en grilla con BFS o distancia Manhattan hacia el jugador en cada intersección; dar a cada uno un comportamiento distinto (perseguidor, emboscador, aleatorio, tímido) para que no se encimen. Casa central con salida escalonada.
- [ ] **3 vidas**: al tocar un fantasma se pierde una vida y se reinician las posiciones (las bolitas comidas se mantienen). 0 vidas → fin.
- [ ] Fin por victoria (183/183) o derrota (sin vidas o con un tiempo límite, por ejemplo 120 s; definirlo).
- [ ] Nota: `60 × (%bolitas comidas) + 40 × rapidez`, con `rapidez = min(1, tiempoIdeal / tiempo)` si se comieron todas y 0 si no (definirlo, ver la duda 3).
- [ ] Pac-Man es 1 nivel por intento (el plan dice "2 niveles" solo para Laberinto y Colapso).
- [ ] Borrar o archivar `RecolectorController.cs` y `Recolector.Core` cuando `PacmanGame` esté listo. Reutilizar los tests de `Diego/Recolector.Tests` como base para los tests del núcleo nuevo.

### 5.3 Colapso: `CollapseGame.cs` (mide rapidez con tiempo límite)
- [ ] Reutiliza `MazeGenerator` (laberinto naranja, diap. 9) con la **meta en el centro** y la bola en una esquina.
- [ ] El piso son baldosas por celda. Se agrupan en **anillos** (anillo = distancia Chebyshev al centro: `max(|x-cx|, |y-cy|)`).
- [ ] **El suelo cae por anillos**, de afuera hacia adentro: cada anillo parpadea en rojo 1 s antes de caer (`isKinematic = false` + desactivar el collider tras 2 s).
- [ ] **Tiempos de derrumbe calculados con BFS** [13]: para cada anillo, `tCaida(anillo) = (distancia BFS mínima desde el inicio a la meta pasando por ese anillo) / velocidadReferencia + margen`, para que siempre exista una ruta posible si el jugador va rápido. Mostrar "derrumbe en Xs" en el HUD (diap. 13).
- [ ] **Caída**: si la bola cae (`y < umbral`), cuenta `caídas++` y reaparece en la última baldosa segura (o en el inicio del nivel).
- [ ] 2 niveles: fácil y difícil (tamaños de laberinto o velocidad de derrumbe distintos).
- [ ] Nota: `100 × min(1, ideal / tiempo) − 15 × caídas`, limitada a [0, 100].

---

## 6. Salida

### `StartScreen.cs`: "7 pantallas creadas por código", vertical y horizontal
Todo con uGUI creado desde C# (`Canvas` + `CanvasScaler` *Scale With Screen Size* 1080×1920, match 0.5) y que se reacomode al girar el celular (escuchar el cambio de `Screen.width/height`).
- [ ] **1. Login**: "Nombre y apellido" + "DNI" (validar 8 dígitos numéricos), botón INGRESAR. Si el DNI ya existe, recupera sus intentos.
- [ ] **2. Menú**: "Hola, {nombre}", 3 tarjetas (miniatura del QR, título con su color, descripción, "N intentos", JUGAR), botón Leaderboard y "Cerrar sesión" (diap. 11).
- [ ] **3. Escanea la hoja**: muestra la miniatura del QR elegido y "Apunta la cámara a la hoja de {juego}". Si ve la hoja equivocada, lo avisa.
- [ ] **4. Calibración / instrucciones**: "Pon la hoja horizontal y toca Calibrar", con la regla de cada juego.
- [ ] **5. HUD en juego**: "‹ Retroceder", "{Juego} {Nivel} (n/2) · tiempo · extra" (vidas y bolitas en Pac-Man, "derrumbe en Xs" en Colapso), y aviso de pausa "QR perdido".
- [ ] **6. Resultado**: nota grande "94 / de 100 puntos", "Prueba completada · intento 1 de 2", "¡Nuevo récord personal!", "Tu promedio en el ranking: X", "Te queda 1 intento en {juego} (cuenta el mejor)", botones "Volver al menú" y "Leaderboard".
- [ ] **7. Leaderboard**: tabla `# | Nombre | Laberinto | Pac-Man | Colapso | Promedio`, ordenada por promedio, con la fila del usuario actual resaltada y marcada "(tú)" (diap. 12).
- [ ] Paleta: azul Laberinto `#3B82F6`, amarillo Pac-Man `#FACC15`, rojo-naranja Colapso `#F97316`, fondo oscuro con difuminados (diap. 11).

### `Leaderboard.cs`: "intentos, ranking, JSON y CSV"
- [ ] Modelo: `Usuario { nombre, dni, intentos: { laberinto: [..], pacman: [..], colapso: [..] } }` e `Intento { nota, fecha, duración, niveles[], caídas, bolitas, abandonado }`.
- [ ] Persistencia **JSON** en `Application.persistentDataPath/talentar_ranking.json` (`JsonUtility` no serializa diccionarios: usar listas o Newtonsoft `com.unity.nuget.newtonsoft-json`).
- [ ] Mejor nota por juego = `max(intentos)`. Un juego sin jugar cuenta 0 en el promedio (o se excluye; ver la duda 3).
- [ ] Promedio = media de las 3 mejores notas, con 1 decimal.
- [ ] Exportar **CSV** (`nombre,dni,laberinto,pacman,colapso,promedio,fecha`) con un botón en el Leaderboard. En Android, ruta mostrada en pantalla o *share intent*.
- [ ] Privacidad mínima: en el ranking mostrar solo el nombre; el DNI va solo en el CSV del evaluador.

### `Celebration.cs`: "cartel 3D y confeti"
- [ ] Al terminar un juego: cartel 3D (TextMeshPro 3D) sobre la hoja con la nota, que aparece con una animación de escala.
- [ ] `ParticleSystem` de confeti (creado por código) si la nota ≥ 70 o es un récord personal.
- [ ] Se oculta a los ~3 s y abre la pantalla de Resultado.

---

## 7. Pruebas (Etapa 4) y ajuste (Etapa 5)

- [ ] Tests EditMode (Unity Test Framework, ya está en el manifest) para la lógica pura: DFS genera un laberinto perfecto (todas las celdas alcanzables), BFS del camino más corto, fórmulas de nota (límites 0 y 100), "cuenta el mejor intento", "abandonar = 0", promedio del ranking, tiempos de derrumbe que siempre permiten llegar.
- [ ] Prueba en PC con webcam: los 3 juegos de inicio a fin.
- [ ] Prueba en Android (APK): tracking estable a 25-40 cm, pausa al tapar el QR, rotación vertical y horizontal, al menos 30 FPS.
- [ ] Ajuste de rastreo: hojas mate, luz mínima definida, tamaño real de 15 cm.
- [ ] Ajuste de colisiones: la bola no atraviesa paredes en el nivel difícil (si pasa, subir los sub-steps o el grosor de las paredes).

---

## 8. Entregables de la exposición que dependen del código

- [ ] Datos reales para la diap. 12 (hoy Piero 94/41/70 y Aaron 78/52/67): sacarlos del CSV exportado.
- [ ] Video o demo en vivo de 4 min con la secuencia de la diap. 13.
- [ ] Actualizar `README.md`: cómo instalar LFS, la licencia de Vuforia, imprimir las hojas y compilar el APK.
- [ ] Integrar el modelo 3D de la base (STL de 160 mm + mango de 90 mm × Ø30) en el repo, en `Models/`, si se quiere versionar.

---

## Dudas abiertas (confirmar antes de codificar)

1. ~~¿Existe código fuera del repo?~~ **Decidido (15/12/2026): se programa desde cero** siguiendo este checklist.
2. **Decidido:** el ranking es **local** (JSON + CSV). La nube queda como "siguiente paso".
3. **Decidido (lo más simple):** la nota del intento es el promedio de fácil y difícil. En Pac-Man, `rapidez = min(1, 90 s / tiempo)` si se comió todo, y 0 si no. Un juego no jugado cuenta 0 en el promedio.
4. **Decidido:** Pac-Man se mueve en grilla (gira solo en intersecciones).
5. **Decidido:** todo va en **inglés**: nombres de clases y variables, comentarios, textos de la UI y las hojas QR. Por ejemplo "Tilt and reach the goal", "Play", "Leaderboard", "Log out", "New personal best!". Las hojas QR ya están regeneradas en inglés.
6. La tabla del leaderboard existía, pero se perdió; se reconstruye según la §6.

## Orden sugerido de trabajo

1. §1 Configuración + §2 base de datos Vuforia (bloquea todo lo demás).
2. `QRMazeAnchor` + `BoardTilt` + `BallController` con un laberinto fijo: valida el "loop" de RA.
3. `MazeGenerator` + nota del Laberinto + `MazeGameManager` (estados, pausa).
4. `StartScreen` + `Leaderboard` (login → menú → resultado → ranking).
5. `CollapseGame` (reutiliza el generador).
6. `PacmanGame` (el más largo: mapa, IA y vidas).
7. `Celebration`, pruebas en Android y ajuste.
