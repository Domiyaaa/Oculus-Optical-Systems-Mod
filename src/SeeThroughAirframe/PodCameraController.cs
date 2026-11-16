using UnityEngine;

namespace SeeThroughAirframe
{
    internal struct PodCameraSettings
    {
        public float BaseFov;
        public float FovTarget;
        public float ZoomSmoothing;
        public float SlewRate;
        public float SlewSmoothing;
        public float TrackResponse;
        public float TrackLeadSeconds;
    }

    internal struct PodCameraOutput
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public float FieldOfView;
        public float AzimuthDeg;
        public float ElevationDeg;
        public float SlewErrorDeg;
    }

    internal sealed class PodCameraController
    {
        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; }
        public float FieldOfView { get; private set; }
        public float AzimuthDeg { get; private set; }
        public float ElevationDeg { get; private set; }
        public float SlewErrorDeg { get; private set; }
        public bool HasLastLos { get; private set; }
        public float FovTarget { get; private set; }
        public float EffectiveSlewRateDeg { get; private set; }
        public bool AcquireBoostActive =>
            Time.unscaledTime < _acquireBoostUntil;

        private Quaternion _lastLosRotation = Quaternion.identity;
        private float _lastFov = 60f;
        private bool _initialized;
        private Unit _lastTarget;
        private float _acquireBoostUntil;
        private const float AcquireBoostRate = 720f;
        private const float AcquireBoostSeconds = 0.8f;
        private const float AcquireBoostResponse = 60f;

        public void Reset()
        {
            _initialized = false;
            HasLastLos = false;
            _lastLosRotation = Quaternion.identity;
            _lastFov = 60f;
            _lastTarget = null;
            _acquireBoostUntil = 0f;
            EffectiveSlewRateDeg = 0f;
            Rotation = Quaternion.identity;
            FieldOfView = 60f;
            FovTarget = 60f;
            AzimuthDeg = 0f;
            ElevationDeg = 0f;
            SlewErrorDeg = 0f;
        }

        public void ResetFov(float fov)
        {
            FovTarget = Mathf.Clamp(fov, 0.5f, 170f);
        }

        public void ZoomBy(float deltaFov)
        {
            FovTarget = Mathf.Clamp(
                FovTarget + deltaFov,
                0.5f,
                170f);
        }

        public void Update(
            Aircraft aircraft,
            PodTargetState target,
            Camera viewCamera,
            float deltaTime,
            PodCameraSettings settings)
        {
            if (aircraft == null)
            {
                return;
            }

            deltaTime = Mathf.Clamp(deltaTime, 0.0001f, 0.1f);
            Position = ResolvePosition(aircraft);
            Quaternion baseRotation = aircraft.transform.rotation;
            float baseFov = Mathf.Clamp(
                settings.BaseFov > 0.1f ? settings.BaseFov : 60f,
                1f,
                170f);
            float requestedFov = settings.FovTarget > 0.1f
                ? settings.FovTarget
                : baseFov;

            if (!_initialized)
            {
                _initialized = true;
                Rotation = baseRotation;
                FovTarget = Mathf.Clamp(requestedFov, 0.5f, 170f);
                FieldOfView = FovTarget;
            }
            else
            {
                FovTarget = Mathf.Clamp(requestedFov, 0.5f, 170f);
            }

            float zoomSmoothing = Mathf.Max(settings.ZoomSmoothing, 0.001f);
            FieldOfView = Mathf.Lerp(
                FieldOfView,
                FovTarget,
                1f - Mathf.Exp(-zoomSmoothing * deltaTime));

            if (target != null && target.Live)
            {
                float lead = target.IsGround
                    ? 0f
                    : Mathf.Clamp(
                        settings.TrackLeadSeconds,
                        0f,
                        0.75f);
                Vector3 aimPoint = target.Position +
                                   target.Velocity * lead;
                Vector3 direction = aimPoint - Position;
                if (direction.sqrMagnitude > 0.01f)
                {
                    Vector3 look = direction.normalized;
                    Vector3 up = Mathf.Abs(
                        Vector3.Dot(look, Vector3.up)) > 0.999f
                        ? Vector3.forward
                        : Vector3.up;
                    Quaternion desired = Quaternion.LookRotation(
                        look,
                        up);
                    if (target.Target != null &&
                        target.Target != _lastTarget)
                    {
                        _lastTarget = target.Target;
                        _acquireBoostUntil =
                            Time.unscaledTime + AcquireBoostSeconds;
                    }

                    bool acquireBoost =
                        Time.unscaledTime < _acquireBoostUntil;
                    float response = Mathf.Max(
                        settings.TrackResponse,
                        0.1f);
                    if (acquireBoost)
                    {
                        response = Mathf.Max(
                            response,
                            AcquireBoostResponse);
                    }

                    float alpha = 1f - Mathf.Exp(
                        -response * deltaTime);
                    if (!acquireBoost &&
                        settings.SlewSmoothing > 0.0001f)
                    {
                        float smoothingAlpha = 1f - Mathf.Exp(
                            -deltaTime /
                            Mathf.Max(settings.SlewSmoothing, 0.001f));
                        alpha = Mathf.Min(alpha, smoothingAlpha);
                    }

                    float slewRate = Mathf.Max(settings.SlewRate, 1f);
                    if (acquireBoost)
                    {
                        slewRate = Mathf.Max(
                            slewRate,
                            AcquireBoostRate);
                    }

                    EffectiveSlewRateDeg = slewRate;
                    Quaternion previous = Rotation;
                    Quaternion candidate = Quaternion.Slerp(
                        previous,
                        desired,
                        alpha);
                    Rotation = Quaternion.RotateTowards(
                        previous,
                        candidate,
                        slewRate * deltaTime);

                    SlewErrorDeg = Quaternion.Angle(Rotation, desired);
                    _lastLosRotation = Rotation;
                    _lastFov = FieldOfView;
                    HasLastLos = true;
                }
            }
            else if (HasLastLos)
            {
                // The pod holds the last target line of sight.
                Rotation = _lastLosRotation;
                _lastFov = FieldOfView;
                SlewErrorDeg = 0f;
                EffectiveSlewRateDeg = 0f;
                _lastTarget = null;
            }
            else
            {
                Rotation = baseRotation;
                SlewErrorDeg = 0f;
                EffectiveSlewRateDeg = 0f;
                _lastTarget = null;
            }

            FieldOfView = Mathf.Clamp(FieldOfView, 0.5f, 170f);
            Vector3 localForward = Quaternion.Inverse(
                aircraft.transform.rotation) *
                (Rotation * Vector3.forward);
            AzimuthDeg = Mathf.Atan2(
                localForward.x,
                localForward.z) * Mathf.Rad2Deg;
            ElevationDeg = Mathf.Asin(
                Mathf.Clamp(localForward.y, -1f, 1f)) * Mathf.Rad2Deg;
        }

        public PodCameraOutput GetOutput()
        {
            return new PodCameraOutput
            {
                Position = Position,
                Rotation = Rotation,
                FieldOfView = FieldOfView,
                AzimuthDeg = AzimuthDeg,
                ElevationDeg = ElevationDeg,
                SlewErrorDeg = SlewErrorDeg
            };
        }

        public string PositionSource { get; private set; } = "aircraft";

        private Vector3 ResolvePosition(Aircraft aircraft)
        {
            if (aircraft.targetCam != null)
            {
                try
                {
                    Transform mount = aircraft.targetCam.GetCamMount();
                    if (mount != null)
                    {
                        PositionSource = "pod mount";
                        return mount.position;
                    }
                }
                catch
                {
                }
            }

            PositionSource = "aircraft";
            return aircraft.transform.position;
        }
    }
}
