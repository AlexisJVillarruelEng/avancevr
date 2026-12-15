using TalentAR.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TalentAR
{
    /// <summary>
    /// Turns the real tilt of the printed sheet into a board slope (gx, gz) with |slope| = sin(angle).
    /// Gravity comes from the phone accelerometer (mapped into the AR camera frame), so it works with any
    /// Vuforia world center. Without an accelerometer (PC + webcam) it uses world down; arrow keys / WASD add tilt.
    /// Includes a 3 degree dead zone, exponential smoothing and a calibration offset saved in PlayerPrefs.
    /// </summary>
    public class BoardTilt : MonoBehaviour
    {
        public Transform Board;
        public Camera ArCamera;

        [Tooltip("Tilt below this angle is ignored.")]
        public float DeadZoneDegrees = 3f;
        [Tooltip("Higher = snappier, lower = smoother.")]
        public float Smoothing = 10f;
        [Tooltip("Slope added by the keyboard (PC testing).")]
        public float KeyboardSlope = 0.35f;

        const string OffsetXKey = "talentar.tilt.offset.x";
        const string OffsetZKey = "talentar.tilt.offset.z";

        Vector2 filtered;
        Vector2 offset;

        /// <summary>Smoothed slope, each component in [-1, 1].</summary>
        public Vector2 Slope => filtered;
        public Vec2 SlopeVec => new Vec2(filtered.x, filtered.y);
        public bool HasAccelerometer => Accelerometer.current != null && Accelerometer.current.enabled;
        public bool IsCalibrated => offset != Vector2.zero;

        void OnEnable()
        {
            InputSystem.settings.compensateForScreenOrientation = true;
            if (Accelerometer.current != null && !Accelerometer.current.enabled)
                InputSystem.EnableDevice(Accelerometer.current);
            offset = new Vector2(PlayerPrefs.GetFloat(OffsetXKey, 0f), PlayerPrefs.GetFloat(OffsetZKey, 0f));
        }

        void OnDisable()
        {
            if (Accelerometer.current != null && Accelerometer.current.enabled)
                InputSystem.DisableDevice(Accelerometer.current);
        }

        void Update()
        {
            Vector2 raw = MeasureRaw() - offset;
            raw = ApplyDeadZone(raw) + KeyboardInput() * KeyboardSlope;
            raw = Vector2.ClampMagnitude(raw, 1f);

            float k = 1f - Mathf.Exp(-Smoothing * Time.unscaledDeltaTime);
            filtered = Vector2.Lerp(filtered, raw, k);
        }

        /// <summary>Stores the current tilt as "flat". Ask the player to hold the sheet level first.</summary>
        public void Calibrate()
        {
            offset = MeasureRaw();
            PlayerPrefs.SetFloat(OffsetXKey, offset.x);
            PlayerPrefs.SetFloat(OffsetZKey, offset.y);
            PlayerPrefs.Save();
            filtered = Vector2.zero;
        }

        public void ResetCalibration()
        {
            offset = Vector2.zero;
            PlayerPrefs.DeleteKey(OffsetXKey);
            PlayerPrefs.DeleteKey(OffsetZKey);
        }

        public void ResetFilter() => filtered = Vector2.zero;

        Vector2 MeasureRaw()
        {
            if (Board == null) return Vector2.zero;
            // gravity in board space; projecting on the board plane gives the slope (sin of the angle)
            Vector3 local = Board.InverseTransformDirection(WorldGravity());
            return new Vector2(local.x, local.z);
        }

        Vector3 WorldGravity()
        {
            var acc = Accelerometer.current;
            if (acc != null && acc.enabled && ArCamera != null)
            {
                Vector3 a = acc.acceleration.ReadValue();
                if (a.sqrMagnitude > 0.25f)
                {
                    // device frame (x right, y up, z out of the screen) -> camera frame (z into the scene)
                    var inCamera = new Vector3(a.x, a.y, -a.z).normalized;
                    return ArCamera.transform.TransformDirection(inCamera);
                }
            }
            return Vector3.down;
        }

        Vector2 ApplyDeadZone(Vector2 v)
        {
            float dead = Mathf.Sin(DeadZoneDegrees * Mathf.Deg2Rad);
            float mag = v.magnitude;
            if (mag <= dead) return Vector2.zero;
            return v * ((mag - dead) / mag); // continuous at the edge of the dead zone
        }

        static Vector2 KeyboardInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;
            var v = Vector2.zero;
            if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) v.x -= 1f;
            if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) v.x += 1f;
            if (kb.upArrowKey.isPressed || kb.wKey.isPressed) v.y += 1f;
            if (kb.downArrowKey.isPressed || kb.sKey.isPressed) v.y -= 1f;
            return Vector2.ClampMagnitude(v, 1f);
        }
    }
}
