using System;

namespace SeeThroughAirframe
{
    [Serializable]
    internal sealed class FlirLookSnapshot
    {
        public int ToneSchema;
        public bool AutoExposure;
        public float AutoExposureBrightnessTarget;
        public float AutoExposureSpeed;
        public int AutoExposureMetering;
        public int AutoExposureMeteringRegion;
        public int AutoExposureBlackSkyMode;
        public float AutoExposureBlackSkyTrim;
        public float AutoExposureDeadband;
        public float AutoExposureUpdateRate;
        public float ExposureCompensation;
        public float ManualExposureEv;
        public float AutoExposureGain;
        public float FlirIntensity;
        public float FlirGain;
        public float FlirContrast;
        public float FlirBrightness;
        public float FlirGamma;
        public float FlirHighlightHeadroom;
        public float FlirWhiteClipKnee;
        public float FlirBlackLevel;
        public float FlirNoise;
        public float FlirScanlines;
        public float NoiseReduction;
        public float HmdOpacity;
        public int FlirPolarity;
        public float FlirColorR;
        public float FlirColorG;
        public float FlirColorB;
        public float FlirColorA;
    }
}
