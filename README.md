# avancevr

Proyecto de Unity **6000.7.0f1**, basado en la plantilla Universal Render Pipeline (URP).

## Para los devs: probar TalentAR en tu teléfono

Antes de empezar, ten en cuenta tres cosas:

1. **Git LFS es obligatorio.** El paquete de Vuforia (`Packages/com.ptc.vuforia.engine-11.4.4.tgz`) está en LFS. Sin LFS, Unity no puede importar Vuforia.
2. **Unity 6000.7.0f1** (no otra versión), con *iOS Build Support* y/o *Android Build Support*.
3. **La license key de Vuforia te la pasa Alexis por privado.** La base `meritovr` solo funciona con una key de su cuenta: con otra key, la app dice *Could not load the QR sheets*. Nunca subas la key, porque el repo es público. Si no se puede compartir, crea tu propia base en tu cuenta con los mismos QR (`Tools/qr/out/*_vuforia.jpg`, width 0.15, nombres `laberinto_vuforia`, `pacman_vuforia` y `colapso_vuforia`) y reemplaza `Assets/StreamingAssets/Vuforia/meritovr.*`.

Pasos:

```bash
brew install git-lfs && git lfs install
git fetch && git checkout feature/talentar-final && git lfs pull
```

1. Abre el proyecto con Unity 6000.7.0f1 y pega la key en ARCamera → *Open Vuforia Engine configuration*.
2. **iPhone (en Mac):** pon tu Team ID en `Assets/TalentAR/Editor/AppleTeamId.txt` y un bundle id propio (por ejemplo `pe.edu.esan.talentar.tunombre`) en `Assets/TalentAR/Editor/AppleBundleId.txt`. Los dos archivos están en git-ignore. Después cierra Unity y corre `Tools/build_ios.sh`. Los detalles están en la sección iOS, más abajo.
3. **Android (Windows, Mac o Linux):** revisa la sección *Android*, más abajo.
4. Imprime `Tools/qr/out/TalentAR_hojas_QR_A4.pdf` al 100 % y prueba:
   - el sentido de la inclinación;
   - el tracking a 25-40 cm;
   - la rotación de pantalla;
   - los 3 juegos;
   - el leaderboard y el CSV exportado.

## Abrir el proyecto

1. Clona este repositorio o descarga el ZIP desde **Code**.
2. En Unity Hub, selecciona **Add → Add project from disk** y elige la carpeta del repositorio.
3. Ábrelo con Unity **6000.7.0f1** (con *iOS Build Support* y/o *Android Build Support*) y espera a que se descarguen los paquetes y se importen los recursos.
4. Abre `Assets/TalentAR/Scenes/TalentAR.unity` (menú **TalentAR > Open game scene**).

## TalentAR: puesta en marcha

- **Vuforia**: el paquete `Packages/com.ptc.vuforia.engine-11.4.4.tgz` se guarda con Git LFS (`brew install git-lfs && git lfs install && git lfs pull`). Si no lo tienes, importa `add-vuforia-package-11-4-4.unitypackage`.
- **Licencia de Vuforia**: la base `meritovr` está firmada por la cuenta de Vuforia de Alexis, así que **solo funciona con una license key de esa cuenta**. Pídesela a Alexis por privado (no la subas: el repo es público) y pégala en ARCamera → *Open Vuforia Engine configuration*, o en `Assets/TalentAR/Editor/VuforiaLicense.txt` (git-ignored; solo se usa si la configuración está vacía). Si la key es de otra cuenta, la app dice *Could not load the QR sheets*. Al abrir el proyecto se aplican solos el nombre de la app, Android IL2CPP + ARM64, la auto-rotación y la escena de build (**TalentAR > Apply project settings** para repetirlo).
- **Base de datos de los QR**: `Assets/StreamingAssets/Vuforia/meritovr.xml/.dat`, con los targets `laberinto_vuforia`, `pacman_vuforia` y `colapso_vuforia` de 15 cm.
- **Hojas para imprimir**: `Tools/qr/out/TalentAR_hojas_QR_A4.pdf`, al 100 % y en papel mate. Para regenerarlas: `python3 Tools/qr/generar_qr.py`.
- **iOS (iPhone, en Mac)**:
  1. Instala Xcode y corre `sudo xcode-select -s /Applications/Xcode.app`. En Xcode → *Settings → Accounts* agrega tu Apple ID (sirve una cuenta gratis).
  2. Pon tu Team ID en `Assets/TalentAR/Editor/AppleTeamId.txt` (una línea; lo ves en Xcode → Accounts o en developer.apple.com → Membership). No se sube.
  3. Crea `Assets/TalentAR/Editor/AppleBundleId.txt` con un id propio, por ejemplo `pe.edu.esan.talentar.tunombre`: `pe.edu.esan.talentar` ya está registrado en el equipo de Alexis y Xcode no te dejará firmarlo. No se sube.
  4. Conecta el iPhone por cable, confía en la Mac y activa *Ajustes → Privacidad y seguridad → Modo desarrollador*.
  5. Cierra Unity y corre `Tools/build_ios.sh` (si Unity está en otra ruta: `UNITY=/ruta/Unity.app/Contents/MacOS/Unity Tools/build_ios.sh`). Genera el proyecto de Xcode, lo compila, lo firma y lo instala.
  6. La primera vez: en el iPhone, *Ajustes → General → VPN y gestión de dispositivos* → confía en tu certificado.
  Los resultados (JSON/CSV) aparecen en Archivos → *En mi iPhone* → TalentAR. Vuforia no funciona en el simulador.
- **Android (Windows, Mac o Linux)**:
  1. En Unity Hub → *Installs* → el engranaje de 6000.7.0f1 → *Add modules*, marca **Android Build Support** con **OpenJDK** y **Android SDK & NDK Tools**. Así no tienes que instalar Android Studio.
  2. Abre el proyecto y pega la key de Vuforia (ver arriba). Al abrirse, el proyecto queda configurado solo: IL2CPP, ARM64, Android 8.0+ (API 26) y el id `pe.edu.esan.talentar`. En Android no hace falta Team ID ni bundle id propio.
  3. Compila con el menú **TalentAR > Build Android (APK)**. La primera vez tarda varios minutos, por IL2CPP. El APK queda en `Builds/Android/TalentAR.apk`.
  4. Instálalo de una de estas dos formas:
     - **Por cable:** en el teléfono ve a *Ajustes → Acerca del teléfono* y toca 7 veces *Número de compilación*. Luego, en *Opciones de desarrollador*, activa la **Depuración USB**. Conecta el teléfono y acepta el aviso. Después corre:
       - Mac/Linux: `~/Library/Android/sdk/platform-tools/adb install -r Builds/Android/TalentAR.apk`, o `adb` si lo tienes en el PATH. El adb de Unity está en `<carpeta del editor>/PlaybackEngines/AndroidPlayer/SDK/platform-tools/`.
       - Windows: `"C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" install -r Builds\Android\TalentAR.apk`
     - **Sin cable:** pasa el APK al teléfono (por Drive, WhatsApp como documento o USB), ábrelo y permite *Instalar apps desconocidas* cuando lo pida.
  5. Abre TalentAR y acepta el permiso de cámara. El teléfono necesita acelerómetro y ser compatible con Vuforia, que es lo normal en cualquier gama media de los últimos años.
  6. **Resultados (JSON/CSV):** quedan en `Android/data/pe.edu.esan.talentar/files/`. Puedes sacarlos con `adb pull /sdcard/Android/data/pe.edu.esan.talentar/files/talentar_ranking.csv`, o conectando el teléfono a la PC en modo *Transferencia de archivos*. Desde Android 11 la app *Archivos* del teléfono no muestra esa carpeta.
  7. **Para ver errores en vivo:** `adb logcat -s Unity Vuforia`.
- **Probar en PC**: con webcam, las flechas o WASD inclinan el tablero. En el celular se usa el acelerómetro.
- **Tests del núcleo** (laberinto, física, notas, ranking): `dotnet test Tests/TalentAR.Core.Tests`.
- **Resultados**: se guardan en `talentar_ranking.json` y `.csv`, dentro de `Application.persistentDataPath` (menú **TalentAR > Open results folder**).

### Código (`Assets/TalentAR/Scripts`, todo en inglés)

| Script | Qué hace |
|---|---|
| `QRMazeAnchor` | Registra los 3 QR y acepta solo el del juego elegido; avisa cuando se encuentra o se pierde |
| `BoardTilt` | Inclinación de la hoja → pendiente (sen θ), con zona muerta de 3°, suavizado y calibración |
| `MazeGameManager` | Orquestador: estados, pausa si se pierde el QR, 2 niveles, 2 intentos, abandonar = 0 |
| `MazeGenerator` + `BallController` + `MazeGame` | Laberinto DFS 10×7 y 18×12; física de la bola (fuerza ×40, 6 u/s, colisión continua) |
| `PacmanGame` | 183 bolitas, 3 vidas, 4 fantasmas con IA en grilla |
| `CollapseGame` | El suelo cae por anillos, con tiempos calculados por BFS |
| `StartScreen` + `UiKit` | Las 7 pantallas creadas por código, en vertical y horizontal |
| `Leaderboard` | Intentos y ranking en JSON; exporta a CSV |
| `Celebration` | Cartel 3D con la nota y confeti |
| `Core/*` | Lógica pura en C# con tests (sin depender de Unity) |

## Proponer cambios

1. Crea un **fork** de este repositorio en tu cuenta de GitHub.
2. Crea una rama, realiza tus cambios y súbelos a tu fork.
3. Abre un **pull request** hacia la rama `main` de este repositorio para que el propietario lo revise.

El repositorio es público. Para subir cambios directamente se necesita una invitación del propietario como colaborador.

## Archivos del proyecto

Se incluyen `Assets`, `Packages` y `ProjectSettings`, junto con sus archivos `.meta`. Las carpetas temporales de Unity (`Library`, `Temp`, `Logs` y `UserSettings`) están excluidas y se regeneran localmente.
