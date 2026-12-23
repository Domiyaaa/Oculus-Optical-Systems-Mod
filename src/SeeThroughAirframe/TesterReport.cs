using System;
using System.Globalization;
using System.Text;

namespace SeeThroughAirframe
{
    [Serializable]
    public sealed class StaReport
    {
        public const int CurrentSchemaVersion = 6;
        public int SchemaVersion;
        public string ModVersion;
        public string Timestamp;
        public string GameVersion;
        public string UnityVersion;
        public string BepInExVersion;
        public string OS;
        public string CPU;
        public string GPU;
        public string GraphicsApi;
        public bool FeedShaderSupported;
        public bool TargetMaskShaderSupported;
        public bool VulkanBuild;
        public int ScreenWidth;
        public int ScreenHeight;
        public float Fps;
        public float FrameMs;
        public float AdaptiveScale;
        public float AdaptiveTargetFps;
        public float FlirResolutionScale;
        public float TargetContourResolutionScale;
        public ReportEntry[] Config;
        public ReportEntry[] Hmd;
        public ReportEntry[] Plume;
        public ReportEntry[] Explosion;
        public ReportEntry[] Assertions;
        public ReportEntry[] AutoExposure;
        public ReportEntry[] Targets;
        public ThermalGlowReport[] Thermal;
        public ReportEntry[] ThermalGlow;
        public ReportEntry[] Gunfire;
        public ReportEntry[] Zoom;
        public ReportEntry[] Isolation;
        public ReportEntry[] Depth;
        public ReportEntry[] Meter;
        public ReportEntry[] InputUI;
        public ReportEntry[] Scene;
        public ReportEntry[] Performance;
        public string[] Recorder;
        public string[] Logs;
        public AutoExposureTraceSample[] Trace;
    }

    [Serializable]
    public sealed class ReportEntry
    {
        public string Key;
        public string Value;

        public ReportEntry()
        {
        }

        public ReportEntry(string key, string value)
        {
            Key = key;
            Value = value;
        }
    }

    [Serializable]
    public sealed class ThermalGlowReport
    {
        public string UnitName;
        public string UnitClass;
        public string Kind;
        public float Intensity;
        public float Distance;
        public float ScreenX;
        public float ScreenY;
        public float ScreenRadius;
        public bool Occluded;
        public bool Selected;
    }

    [Serializable]
    public sealed class AutoExposureTraceSample
    {
        public float Time;
        public string Polarity;
        public string Source;
        public string Region;
        public string BlackSkyMode;
        public float RawLuma;
        public float TrimmedLuma;
        public float SignalPre;
        public float SignalPost;
        public float Target;
        public float EV;
        public float DesiredEV;
        public float ErrorEV;
        public float MeterAgeMs;
        public string Mode;
        public float AutoGain;
        public float ManualGain;
        public float Compensation;
        public float Exposure;
        public int Samples;
        public string Error;
    }

    public static class TesterReportJson
    {
        public static string ToJson(StaReport report)
        {
            if (report == null)
            {
                return "{}";
            }

            StringBuilder sb = new StringBuilder(64 * 1024);
            sb.Append("{\n");
            int field = 0;
            AppendIntField(sb, ref field, "SchemaVersion", report.SchemaVersion);
            AppendStringField(sb, ref field, "ModVersion", report.ModVersion);
            AppendStringField(sb, ref field, "Timestamp", report.Timestamp);
            AppendStringField(sb, ref field, "GameVersion", report.GameVersion);
            AppendStringField(sb, ref field, "UnityVersion", report.UnityVersion);
            AppendStringField(sb, ref field, "BepInExVersion", report.BepInExVersion);
            AppendStringField(sb, ref field, "OS", report.OS);
            AppendStringField(sb, ref field, "CPU", report.CPU);
            AppendStringField(sb, ref field, "GPU", report.GPU);
            AppendStringField(sb, ref field, "GraphicsApi", report.GraphicsApi);
            AppendBoolField(
                sb,
                ref field,
                "FeedShaderSupported",
                report.FeedShaderSupported);
            AppendBoolField(
                sb,
                ref field,
                "TargetMaskShaderSupported",
                report.TargetMaskShaderSupported);
            AppendBoolField(sb, ref field, "VulkanBuild", report.VulkanBuild);
            AppendIntField(sb, ref field, "ScreenWidth", report.ScreenWidth);
            AppendIntField(sb, ref field, "ScreenHeight", report.ScreenHeight);
            AppendFloatField(sb, ref field, "Fps", report.Fps);
            AppendFloatField(sb, ref field, "FrameMs", report.FrameMs);
            AppendFloatField(sb, ref field, "AdaptiveScale", report.AdaptiveScale);
            AppendFloatField(
                sb,
                ref field,
                "AdaptiveTargetFps",
                report.AdaptiveTargetFps);
            AppendFloatField(
                sb,
                ref field,
                "FlirResolutionScale",
                report.FlirResolutionScale);
            AppendFloatField(
                sb,
                ref field,
                "TargetContourResolutionScale",
                report.TargetContourResolutionScale);
            AppendEntriesField(sb, ref field, "Config", report.Config);
            AppendEntriesField(sb, ref field, "Hmd", report.Hmd);
            AppendEntriesField(sb, ref field, "Plume", report.Plume);
            AppendEntriesField(
                sb,
                ref field,
                "Explosion",
                report.Explosion);
            AppendEntriesField(
                sb,
                ref field,
                "Assertions",
                report.Assertions);
            AppendEntriesField(sb, ref field, "AutoExposure", report.AutoExposure);
            AppendEntriesField(sb, ref field, "Targets", report.Targets);
            AppendThermalField(sb, ref field, "Thermal", report.Thermal);
            AppendEntriesField(sb, ref field, "ThermalGlow", report.ThermalGlow);
            AppendEntriesField(sb, ref field, "Gunfire", report.Gunfire);
            AppendEntriesField(sb, ref field, "Zoom", report.Zoom);
            AppendEntriesField(sb, ref field, "Isolation", report.Isolation);
            AppendEntriesField(sb, ref field, "Depth", report.Depth);
            AppendEntriesField(sb, ref field, "Meter", report.Meter);
            AppendEntriesField(sb, ref field, "InputUI", report.InputUI);
            AppendEntriesField(sb, ref field, "Scene", report.Scene);
            AppendEntriesField(sb, ref field, "Performance", report.Performance);
            AppendStringArrayField(sb, ref field, "Recorder", report.Recorder);
            AppendStringArrayField(sb, ref field, "Logs", report.Logs);
            AppendTraceField(sb, ref field, "Trace", report.Trace);
            sb.Append("\n}\n");
            return sb.ToString();
        }

        private static void AppendStringField(
            StringBuilder sb,
            ref int field,
            string name,
            string value)
        {
            BeginField(sb, ref field, name);
            AppendJsonString(sb, value);
        }

        private static void AppendIntField(
            StringBuilder sb,
            ref int field,
            string name,
            int value)
        {
            BeginField(sb, ref field, name);
            sb.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        private static void AppendFloatField(
            StringBuilder sb,
            ref int field,
            string name,
            float value)
        {
            BeginField(sb, ref field, name);
            AppendJsonNumber(sb, value);
        }

        private static void AppendBoolField(
            StringBuilder sb,
            ref int field,
            string name,
            bool value)
        {
            BeginField(sb, ref field, name);
            sb.Append(value ? "true" : "false");
        }

        private static void AppendEntriesField(
            StringBuilder sb,
            ref int field,
            string name,
            ReportEntry[] entries)
        {
            BeginField(sb, ref field, name);
            sb.Append("[");
            if (entries != null)
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    if (i > 0)
                    {
                        sb.Append(",");
                    }

                    sb.Append("\n    {\"Key\": ");
                    AppendJsonString(sb, entries[i] != null ? entries[i].Key : string.Empty);
                    sb.Append(", \"Value\": ");
                    AppendJsonString(sb, entries[i] != null ? entries[i].Value : string.Empty);
                    sb.Append("}");
                }
            }

            if (entries != null && entries.Length > 0)
            {
                sb.Append("\n  ");
            }

            sb.Append("]");
        }

        private static void AppendThermalField(
            StringBuilder sb,
            ref int field,
            string name,
            ThermalGlowReport[] reports)
        {
            BeginField(sb, ref field, name);
            sb.Append("[");
            if (reports != null)
            {
                for (int i = 0; i < reports.Length; i++)
                {
                    if (i > 0)
                    {
                        sb.Append(",");
                    }

                    ThermalGlowReport report = reports[i];
                    sb.Append("\n    {");
                    if (report == null)
                    {
                        sb.Append("}");
                        continue;
                    }

                    sb.Append("\"UnitName\": ");
                    AppendJsonString(sb, report.UnitName);
                    sb.Append(", \"UnitClass\": ");
                    AppendJsonString(sb, report.UnitClass);
                    sb.Append(", \"Kind\": ");
                    AppendJsonString(sb, report.Kind);
                    sb.Append(", \"Intensity\": ");
                    AppendJsonNumber(sb, report.Intensity);
                    sb.Append(", \"Distance\": ");
                    AppendJsonNumber(sb, report.Distance);
                    sb.Append(", \"ScreenX\": ");
                    AppendJsonNumber(sb, report.ScreenX);
                    sb.Append(", \"ScreenY\": ");
                    AppendJsonNumber(sb, report.ScreenY);
                    sb.Append(", \"ScreenRadius\": ");
                    AppendJsonNumber(sb, report.ScreenRadius);
                    sb.Append(", \"Occluded\": ");
                    sb.Append(report.Occluded ? "true" : "false");
                    sb.Append(", \"Selected\": ");
                    sb.Append(report.Selected ? "true" : "false");
                    sb.Append("}");
                }
            }

            if (reports != null && reports.Length > 0)
            {
                sb.Append("\n  ");
            }

            sb.Append("]");
        }

        private static void AppendStringArrayField(
            StringBuilder sb,
            ref int field,
            string name,
            string[] values)
        {
            BeginField(sb, ref field, name);
            sb.Append("[");
            if (values != null)
            {
                for (int i = 0; i < values.Length; i++)
                {
                    if (i > 0)
                    {
                        sb.Append(", ");
                    }

                    AppendJsonString(sb, values[i]);
                }
            }

            sb.Append("]");
        }

        private static void AppendTraceField(
            StringBuilder sb,
            ref int field,
            string name,
            AutoExposureTraceSample[] samples)
        {
            BeginField(sb, ref field, name);
            sb.Append("[");
            if (samples != null)
            {
                for (int i = 0; i < samples.Length; i++)
                {
                    if (i > 0)
                    {
                        sb.Append(",");
                    }

                    AutoExposureTraceSample sample = samples[i];
                    sb.Append("\n    {");
                    if (sample == null)
                    {
                        sb.Append("}");
                        continue;
                    }

                    sb.Append("\"Time\": ");
                    AppendJsonNumber(sb, sample.Time);
                    sb.Append(", \"Polarity\": ");
                    AppendJsonString(sb, sample.Polarity);
                    sb.Append(", \"Source\": ");
                    AppendJsonString(sb, sample.Source);
                    sb.Append(", \"Region\": ");
                    AppendJsonString(sb, sample.Region);
                    sb.Append(", \"BlackSkyMode\": ");
                    AppendJsonString(sb, sample.BlackSkyMode);
                    sb.Append(", \"RawLuma\": ");
                    AppendJsonNumber(sb, sample.RawLuma);
                    sb.Append(", \"TrimmedLuma\": ");
                    AppendJsonNumber(sb, sample.TrimmedLuma);
                    sb.Append(", \"SignalPre\": ");
                    AppendJsonNumber(sb, sample.SignalPre);
                    sb.Append(", \"SignalPost\": ");
                    AppendJsonNumber(sb, sample.SignalPost);
                    sb.Append(", \"Target\": ");
                    AppendJsonNumber(sb, sample.Target);
                    sb.Append(", \"EV\": ");
                    AppendJsonNumber(sb, sample.EV);
                    sb.Append(", \"DesiredEV\": ");
                    AppendJsonNumber(sb, sample.DesiredEV);
                    sb.Append(", \"ErrorEV\": ");
                    AppendJsonNumber(sb, sample.ErrorEV);
                    sb.Append(", \"MeterAgeMs\": ");
                    AppendJsonNumber(sb, sample.MeterAgeMs);
                    sb.Append(", \"Mode\": ");
                    AppendJsonString(sb, sample.Mode);
                    sb.Append(", \"AutoGain\": ");
                    AppendJsonNumber(sb, sample.AutoGain);
                    sb.Append(", \"ManualGain\": ");
                    AppendJsonNumber(sb, sample.ManualGain);
                    sb.Append(", \"Compensation\": ");
                    AppendJsonNumber(sb, sample.Compensation);
                    sb.Append(", \"Exposure\": ");
                    AppendJsonNumber(sb, sample.Exposure);
                    sb.Append(", \"Samples\": ");
                    sb.Append(sample.Samples.ToString(CultureInfo.InvariantCulture));
                    sb.Append(", \"Error\": ");
                    AppendJsonString(sb, sample.Error);
                    sb.Append("}");
                }
            }

            if (samples != null && samples.Length > 0)
            {
                sb.Append("\n  ");
            }

            sb.Append("]");
        }

        private static void BeginField(
            StringBuilder sb,
            ref int field,
            string name)
        {
            if (field > 0)
            {
                sb.Append(",");
            }

            field++;
            sb.Append("\n  \"");
            sb.Append(name);
            sb.Append("\": ");
        }

        private static void AppendJsonString(StringBuilder sb, string value)
        {
            if (value == null)
            {
                sb.Append("null");
                return;
            }

            sb.Append("\"");
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"':
                        sb.Append("\\\"");
                        break;
                    case '\\':
                        sb.Append("\\\\");
                        break;
                    case '\n':
                        sb.Append("\\n");
                        break;
                    case '\r':
                        sb.Append("\\r");
                        break;
                    case '\t':
                        sb.Append("\\t");
                        break;
                    default:
                        if (c < 32)
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }

                        break;
                }
            }

            sb.Append("\"");
        }

        private static void AppendJsonNumber(StringBuilder sb, float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                sb.Append("null");
                return;
            }

            sb.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }
    }
}

