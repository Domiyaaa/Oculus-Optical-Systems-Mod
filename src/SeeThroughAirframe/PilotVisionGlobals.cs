using UnityEngine;

namespace SeeThroughAirframe
{
    internal static class PilotVisionGlobals
    {
        public static readonly int Window = Shader.PropertyToID("_PilotVisionWindow");
        public static readonly int Aspect = Shader.PropertyToID("_PilotVisionAspect");
        public static readonly int ArCanopyActive = Shader.PropertyToID("_PilotVisionArCanopyActive");
        public static readonly int CornerRadius = Shader.PropertyToID("_PilotVisionCornerRadius");
        public static readonly int Feather = Shader.PropertyToID("_PilotVisionFeather");

        public static readonly int OverlayColor = Shader.PropertyToID("_PilotVisionOverlayColor");
        public static readonly int FlirActive = Shader.PropertyToID("_PilotVisionFlirActive");
        public static readonly int FlirIntensity = Shader.PropertyToID("_PilotVisionFlirIntensity");
        public static readonly int Polarity = Shader.PropertyToID("_PilotVisionPolarity");
        public static readonly int Gain = Shader.PropertyToID("_PilotVisionGain");
        public static readonly int Contrast = Shader.PropertyToID("_PilotVisionContrast");
        public static readonly int Brightness = Shader.PropertyToID("_PilotVisionBrightness");
        public static readonly int Gamma = Shader.PropertyToID("_PilotVisionGamma");
        public static readonly int Noise = Shader.PropertyToID("_PilotVisionNoise");
        public static readonly int Scanlines = Shader.PropertyToID("_PilotVisionScanlines");
        public static readonly int BlackLevel = Shader.PropertyToID("_PilotVisionBlackLevel");
        public static readonly int FeedSize = Shader.PropertyToID("_PilotVisionFeedSize");
        public static readonly int DisplayPixels = Shader.PropertyToID("_PilotVisionDisplayPixels");
        public static readonly int PixelGrid = Shader.PropertyToID("_PilotVisionPixelGrid");
        public static readonly int PixelSoftness = Shader.PropertyToID("_PilotVisionPixelSoftness");
        public static readonly int StartupMode = Shader.PropertyToID("_PilotVisionStartupMode");
        public static readonly int StartupProgress = Shader.PropertyToID("_PilotVisionStartupProgress");
        public static readonly int StartupDirection = Shader.PropertyToID("_PilotVisionStartupDirection");
        public static readonly int StartupSoftness = Shader.PropertyToID("_PilotVisionStartupSoftness");
        public static readonly int StartupBandCount = Shader.PropertyToID("_PilotVisionStartupBandCount");
        public static readonly int StartupLineThickness = Shader.PropertyToID("_PilotVisionStartupLineThickness");
        public static readonly int StartupLineBrightness = Shader.PropertyToID("_PilotVisionStartupLineBrightness");
        public static readonly int StartupCenter = Shader.PropertyToID("_PilotVisionStartupCenter");
        public static readonly int StartupGlitchIntensity = Shader.PropertyToID("_PilotVisionStartupGlitchIntensity");
        public static readonly int StartupGlitchFrequency = Shader.PropertyToID("_PilotVisionStartupGlitchFrequency");
        public static readonly int StartupBeamHeight = Shader.PropertyToID("_PilotVisionStartupBeamHeight");
        public static readonly int StartupBeamBrightness = Shader.PropertyToID("_PilotVisionStartupBeamBrightness");
        public static readonly int NoiseReduction = Shader.PropertyToID("_PilotVisionNoiseReduction");
        public static readonly int Exposure = Shader.PropertyToID("_PilotVisionExposure");
        public static readonly int ManualGain = Shader.PropertyToID("_PilotVisionManualGain");

        public static readonly int FrameColor = Shader.PropertyToID("_PilotVisionFrameColor");
        public static readonly int FrameBrightness = Shader.PropertyToID("_PilotVisionFrameBrightness");
        public static readonly int GlowBrightness = Shader.PropertyToID("_PilotVisionGlowBrightness");
        public static readonly int BorderWidth = Shader.PropertyToID("_PilotVisionBorderWidth");
        public static readonly int GlowWidth = Shader.PropertyToID("_PilotVisionGlowWidth");
        public static readonly int ShadowWidth = Shader.PropertyToID("_PilotVisionShadowWidth");
        public static readonly int ShadowOpacity = Shader.PropertyToID("_PilotVisionShadowOpacity");
        public static readonly int FrameOpacity = Shader.PropertyToID("_PilotVisionFrameOpacity");

        public static readonly int TargetCount = Shader.PropertyToID("_PilotVisionTargetCount");
        public static readonly int Targets = Shader.PropertyToID("_PilotVisionTargets");
        public static readonly int TargetMeta = Shader.PropertyToID("_PilotVisionTargetMeta");
        public static readonly int TargetColor = Shader.PropertyToID("_PilotVisionTargetColor");
        public static readonly int TargetOpacity = Shader.PropertyToID("_PilotVisionTargetOpacity");
        public static readonly int TargetLastKnownOpacity = Shader.PropertyToID("_PilotVisionTargetLastKnownOpacity");
        public static readonly int TargetThickness = Shader.PropertyToID("_PilotVisionTargetThickness");
        public static readonly int TargetStyle = Shader.PropertyToID("_PilotVisionTargetStyle");
        public static readonly int TargetGap = Shader.PropertyToID("_PilotVisionTargetGap");
        public static readonly int TargetArmLength = Shader.PropertyToID("_PilotVisionTargetArmLength");
        public static readonly int TargetRotation = Shader.PropertyToID("_PilotVisionTargetRotation");
        public static readonly int TargetMarkerOpacity = Shader.PropertyToID("_PilotVisionTargetMarkerOpacity");
        public static readonly int TargetUseTexture = Shader.PropertyToID("_PilotVisionTargetUseTexture");
        public static readonly int TargetTexture = Shader.PropertyToID("_PilotVisionTargetTexture");
        public static readonly int TargetTextureUseColor = Shader.PropertyToID("_PilotVisionTargetTextureUseColor");
        public static readonly int TargetTextureAspect = Shader.PropertyToID("_PilotVisionTargetTextureAspect");

        public static readonly int TurretCount = Shader.PropertyToID("_PilotVisionTurretCount");
        public static readonly int TurretAim = Shader.PropertyToID("_PilotVisionTurretAim");
        public static readonly int TurretMeta = Shader.PropertyToID("_PilotVisionTurretMeta");
        public static readonly int TurretAzLimits = Shader.PropertyToID("_PilotVisionTurretAzLimits");
        public static readonly int TurretElLimits = Shader.PropertyToID("_PilotVisionTurretElLimits");
        public static readonly int TurretBoxLabel = Shader.PropertyToID("_PilotVisionTurretBoxLabel");
        public static readonly int TurretBoxSize = Shader.PropertyToID("_PilotVisionTurretBoxSize");
        public static readonly int TurretBoxMargin = Shader.PropertyToID("_PilotVisionTurretBoxMargin");
        public static readonly int TurretWindowPixels = Shader.PropertyToID("_PilotVisionTurretWindowPixels");
        public static readonly int TurretStyle = Shader.PropertyToID("_PilotVisionTurretStyle");
        public static readonly int TurretFlags = Shader.PropertyToID("_PilotVisionTurretFlags");
        public static readonly int TurretFlags2 = Shader.PropertyToID("_PilotVisionTurretFlags2");
        public static readonly int TurretLayout = Shader.PropertyToID("_PilotVisionTurretLayout");
        public static readonly int TurretLimited = Shader.PropertyToID("_PilotVisionTurretLimited");
        public static readonly int TurretPrimaryColor = Shader.PropertyToID("_PilotVisionTurretPrimaryColor");
        public static readonly int TurretSecondaryColor = Shader.PropertyToID("_PilotVisionTurretSecondaryColor");
        public static readonly int TurretTextColor = Shader.PropertyToID("_PilotVisionTurretTextColor");
        public static readonly int TurretOpacity = Shader.PropertyToID("_PilotVisionTurretOpacity");

        public static readonly int TargetMask = Shader.PropertyToID("_PilotVisionTargetMask");
        public static readonly int TargetMaskVP = Shader.PropertyToID("_PilotVisionTargetMaskVP");
        public static readonly int TargetMaskFlipY = Shader.PropertyToID("_PilotVisionTargetMaskFlipY");
        public static readonly int TargetMaskActive = Shader.PropertyToID("_PilotVisionTargetMaskActive");
        public static readonly int TargetMaskFillOpacity = Shader.PropertyToID("_PilotVisionTargetMaskFillOpacity");
        public static readonly int TargetMaskOutlineOpacity = Shader.PropertyToID("_PilotVisionTargetMaskOutlineOpacity");
        public static readonly int TargetMaskOutlineThickness = Shader.PropertyToID("_PilotVisionTargetMaskOutlineThickness");
        public static readonly int TargetMaskDebug = Shader.PropertyToID("_PilotVisionTargetMaskDebug");
        public static readonly int TargetContourActive = Shader.PropertyToID("_PilotVisionTargetContourActive");
        public static readonly int TargetContourColor = Shader.PropertyToID("_PilotVisionTargetContourColor");
        public static readonly int TargetContourThickness = Shader.PropertyToID("_PilotVisionTargetContourThickness");
        public static readonly int TargetContourOpacity = Shader.PropertyToID("_PilotVisionTargetContourOpacity");
        public static readonly int TargetContourSmoothing = Shader.PropertyToID("_PilotVisionTargetContourSmoothing");

        public static readonly int IrMask = Shader.PropertyToID("_PilotVisionIrMask");
        public static readonly int IrMaskActive = Shader.PropertyToID("_PilotVisionIrMaskActive");
        public static readonly int IrMaskOpacity = Shader.PropertyToID("_PilotVisionIrMaskOpacity");
        public static readonly int IrMaskFlipY = Shader.PropertyToID("_PilotVisionIrMaskFlipY");
        public static readonly int IrMaskFeather = Shader.PropertyToID("_PilotVisionIrMaskFeather");
        public static readonly int IrMaskGlow = Shader.PropertyToID("_PilotVisionIrMaskGlow");
        public static readonly int IrMaskDebug = Shader.PropertyToID("_PilotVisionIrMaskDebug");

        public static readonly int EffectMask = Shader.PropertyToID("_PilotVisionEffectMask");
        public static readonly int EffectMaskActive = Shader.PropertyToID("_PilotVisionEffectMaskActive");
        public static readonly int EffectMaskOpacity = Shader.PropertyToID("_PilotVisionEffectMaskOpacity");
        public static readonly int EffectMaskVP = Shader.PropertyToID("_PilotVisionEffectMaskVP");
        public static readonly int EffectMaskFlipY = Shader.PropertyToID("_PilotVisionEffectMaskFlipY");
        public static readonly int EffectMaskFeather = Shader.PropertyToID("_PilotVisionEffectMaskFeather");
        public static readonly int EffectMaskGlow = Shader.PropertyToID("_PilotVisionEffectMaskGlow");
        public static readonly int ParticleMaskTex = Shader.PropertyToID("_ParticleMaskTex");
        public static readonly int ParticleMaskAlpha = Shader.PropertyToID("_ParticleMaskAlpha");
        public static readonly int ParticleMaskCold = Shader.PropertyToID("_ParticleMaskCold");
        public static readonly int ParticleMaskVertexColor = Shader.PropertyToID("_ParticleMaskVertexColor");
        public static readonly int ParticleMaskShapeMode = Shader.PropertyToID("_ParticleMaskShapeMode");

        public static readonly int Zoom = Shader.PropertyToID("_PilotVisionZoom");
        public static readonly int VisionMode = Shader.PropertyToID("_PilotVisionVisionMode");
        public static readonly int HotEffects = Shader.PropertyToID("_PilotVisionHotEffects");
        public static readonly int LightAmpBloom = Shader.PropertyToID("_PilotVisionLightAmpBloom");
        public static readonly int DigitalBlur = Shader.PropertyToID("_PilotVisionDigitalBlur");
        public static readonly int SensorDistortionActive = Shader.PropertyToID("_PilotVisionSensorDistortionActive");
        public static readonly int SensorDistortionStrength = Shader.PropertyToID("_PilotVisionSensorDistortionStrength");
        public static readonly int SensorDistortionTime = Shader.PropertyToID("_PilotVisionSensorDistortionTime");
        public static readonly int SensorDistortionFrequency = Shader.PropertyToID("_PilotVisionSensorDistortionFrequency");
        public static readonly int SensorDistortionPixelSize = Shader.PropertyToID("_PilotVisionSensorDistortionPixelSize");
        public static readonly int SensorDeadPixelActive = Shader.PropertyToID("_PilotVisionSensorDeadPixelActive");
        public static readonly int SensorDeadPixelCount = Shader.PropertyToID("_PilotVisionSensorDeadPixelCount");
        public static readonly int SensorDeadPixelSize = Shader.PropertyToID("_PilotVisionSensorDeadPixelSize");
        public static readonly int SensorDeadPixelSeed = Shader.PropertyToID("_PilotVisionSensorDeadPixelSeed");
        public static readonly int SensorDeadPixelStyle = Shader.PropertyToID("_PilotVisionSensorDeadPixelStyle");
        public static readonly int SensorDeadPixelOpacity = Shader.PropertyToID("_PilotVisionSensorDeadPixelOpacity");
        public static readonly int SensorDeadPixelColor = Shader.PropertyToID("_PilotVisionSensorDeadPixelColor");
        public static readonly int SensorDeadPixelMask = Shader.PropertyToID("_PilotVisionSensorDeadPixelMask");
        public static readonly int SensorDeadPixelMaskSize = Shader.PropertyToID("_PilotVisionSensorDeadPixelMaskSize");
    }
}
