# Estado TalentAR (15/12/2026)

**Fase:** código de la versión final escrito; falta abrirlo en Unity y probarlo en un dispositivo.

**Decisiones**
- El tablero ocupa toda la hoja de 15 cm (ajustado por su lado mayor) y un cuadrado oscuro tapa el papel. El Maze conserva 10×7 y 18×12 (franjas oscuras arriba y abajo).
- Cada dev de iOS usa su propio Team ID y bundle id (`AppleTeamId.txt`, `AppleBundleId.txt`, git-ignored). La key de Vuforia debe ser de la cuenta de Alexis (dueña de la base `meritovr`).
- Se programa desde cero; todo en inglés; simple, funcional y de calidad.
- Nota del intento = promedio de fácil y difícil. Pac-Man: rapidez = min(1, 90 s / tiempo) solo si se come todo. Un juego no jugado cuenta 0.
- Pac-Man se mueve en grilla. El ranking es local (JSON + CSV).
- La física de la bola es propia (`Core/BallPhysics`) y no usa Rigidbody: a la escala real de AR (15 cm) los Rigidbody son inestables. Mantiene el mismo modelo: fuerza ×40, máximo 6 u/s y colisión continua.
- La gravedad sale del acelerómetro (sirve con cualquier World Center). En PC se usan las flechas o WASD.

**Hecho**
- `Assets/TalentAR/`: 10 scripts del plan + base de minijuegos, UI y núcleo. Escena `TalentAR.unity` (ARCamera + objeto `TalentAR`).
- BD Vuforia `meritovr` (3 targets, 15 cm) en `StreamingAssets`.
- 33 tests del núcleo OK (`dotnet test Tests/TalentAR.Core.Tests`). Los scripts compilan sin errores ni advertencias fuera de Unity (referencias de UnityEngine 2021.3, la DLL real de Vuforia 11.4 y stubs de uGUI/Input System). Compilan en Unity 6000.7.0f1 real (0 errores) y el build de iOS se instaló en el iPhone el 15/12/2026. El proyecto quedó actualizado a 6000.7.0f1.
- La licencia va en `Assets/TalentAR/Editor/VuforiaLicense.txt` (git-ignored).

**Pendiente**
0. Resuelto (15/12/2026): la base `meritovr` carga en el iPhone. La key de ARCamera (Vuforia Configuration) tiene prioridad; `VuforiaLicense.txt` solo llena una configuración vacía. Siguiente: probar en el iPhone tilt, tracking, rotación, 3 juegos, ranking y CSV.
1. Hecho: el proyecto usa Unity **6000.7.0f1** (cada dev instala esa versión con iOS/Android). Luego `sudo xcode-select -s /Applications/Xcode.app`, abrir el proyecto y entrar en Play con la webcam.
2. iOS: conectar el iPhone (Modo desarrollador) y correr `Tools/build_ios.sh`. El Team ID está en `AppleTeamId.txt` (git-ignored). Probar en iPhone/Android: acelerómetro (sentido de la inclinación), tracking a 25-40 cm, rotación de pantalla.
3. Calibrar las velocidades y los tiempos con un piloto.
4. Instalar git-lfs antes de commitear (el tgz de Vuforia está con `skip-worktree` para que no se suba por error).
5. Opcional: borrar `Assets/Diego`, `avanceproy.*` y `Assets/TutorialInfo` (están en el historial de git).
