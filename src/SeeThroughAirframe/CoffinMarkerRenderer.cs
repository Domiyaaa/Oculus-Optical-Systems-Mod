using System;
using UnityEngine;

namespace SeeThroughAirframe
{
    public enum CoffinMarkerShape
    {
        Gate = 0,
        SplitGate = 1,
        DiamondGate = 2,
        CornerLock = 3,
        ChevronLock = 4,
        FourDotGate = 5,
        CircleGate = 6,
        ReconBox = 7,
        TBracket = 8,
        CrosshairGate = 9,
        TwinDiamond = 10,
        SegmentedRing = 11,
        TrackBracket = 12,
        TreadGate = 13,
        GroundDiamond = 14,
        SieveGate = 15,
        LowProfileCross = 16,
        VehicleBox = 17,
        ReconLadder = 18,
        SplitTrack = 19,
        AnchorGate = 20
    }

    internal sealed class CoffinMarkerSettings
    {
        public CoffinMarkerShape EnemyShape = CoffinMarkerShape.Gate;
        public CoffinMarkerShape EnemyGroundShape = CoffinMarkerShape.TreadGate;
        public CoffinMarkerShape FriendlyAirShape = CoffinMarkerShape.CircleGate;
        public CoffinMarkerShape FriendlyGroundShape = CoffinMarkerShape.ReconBox;
        public CoffinMarkerShape LockedShape = CoffinMarkerShape.CornerLock;
        public float Size = 1f;
        public float Thickness = 1.4f;
        public float Gap = 0.22f;
        public float Opacity = 1f;
        public Color Color = new Color(0.35f, 1f, 0.52f, 1f);
        public Color EnemyGroundColor = new Color(1f, 0.72f, 0.22f, 1f);
        public Color FriendlyColor = new Color(0.2f, 0.68f, 1f, 1f);
        public Color LockedColor = new Color(1f, 0.55f, 0.18f, 1f);
        public bool ShowFriendly = true;
        public bool ShowGround = true;
        public bool ShowName = true;
        public bool ShowRange = true;
        public bool ShowType = false;
        public bool ShowLockedLabel = true;
        public float LabelScale = 1f;
        public bool ShowHitmarker = true;
        public Color HitmarkerColor = Color.white;
        public float HitmarkerSize = 1f;
        public float HitmarkerThickness = 1.5f;
        public float HitmarkerOpacity = 1f;
        public float HitmarkerDuration = 0.25f;

        public void CopyFrom(CoffinMarkerSettings other)
        {
            if (other == null)
            {
                return;
            }

            EnemyShape = other.EnemyShape;
            EnemyGroundShape = other.EnemyGroundShape;
            FriendlyAirShape = other.FriendlyAirShape;
            FriendlyGroundShape = other.FriendlyGroundShape;
            LockedShape = other.LockedShape;
            Size = other.Size;
            Thickness = other.Thickness;
            Gap = other.Gap;
            Opacity = other.Opacity;
            Color = other.Color;
            EnemyGroundColor = other.EnemyGroundColor;
            FriendlyColor = other.FriendlyColor;
            LockedColor = other.LockedColor;
            ShowFriendly = other.ShowFriendly;
            ShowGround = other.ShowGround;
            ShowName = other.ShowName;
            ShowRange = other.ShowRange;
            ShowType = other.ShowType;
            ShowLockedLabel = other.ShowLockedLabel;
            LabelScale = other.LabelScale;
        }
    }

    internal static class CoffinMarkerRenderer
    {
        public static void DrawMarker(
            Vector2 center,
            float size,
            CoffinMarkerShape shape,
            Color color,
            float thickness,
            float gap)
        {
            if (size < 2f)
            {
                return;
            }

            thickness = Mathf.Max(1f, thickness);
            float half = size * 0.5f;
            float gapSize = Mathf.Clamp(gap, 0.02f, 0.65f);
            float arm = Mathf.Max(3f, size * 0.34f);
            switch (shape)
            {
                case CoffinMarkerShape.SplitGate:
                    DrawSplitGate(center, half, arm, thickness, color);
                    break;
                case CoffinMarkerShape.DiamondGate:
                    DrawDiamondGate(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.CornerLock:
                    DrawCornerLock(center, half, arm, thickness, color);
                    break;
                case CoffinMarkerShape.ChevronLock:
                    DrawChevronLock(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.FourDotGate:
                    DrawFourDotGate(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.CircleGate:
                    DrawCircleGate(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.ReconBox:
                    DrawReconBox(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.TBracket:
                    DrawTBracket(center, half, arm, thickness, color);
                    break;
                case CoffinMarkerShape.CrosshairGate:
                    DrawCrosshairGate(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.TwinDiamond:
                    DrawTwinDiamond(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.SegmentedRing:
                    DrawSegmentedRing(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.TrackBracket:
                    DrawTrackBracket(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.TreadGate:
                    DrawTreadGate(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.GroundDiamond:
                    DrawGroundDiamond(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.SieveGate:
                    DrawSieveGate(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.LowProfileCross:
                    DrawLowProfileCross(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.VehicleBox:
                    DrawVehicleBox(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.ReconLadder:
                    DrawReconLadder(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.SplitTrack:
                    DrawSplitTrack(center, half, thickness, color);
                    break;
                case CoffinMarkerShape.AnchorGate:
                    DrawAnchorGate(center, half, thickness, color);
                    break;
                default:
                    DrawGate(center, half, arm, gapSize, thickness, color);
                    break;
            }
        }

        public static void DrawPreview(
            Rect rect,
            CoffinMarkerSettings settings)
        {
            if (settings == null || rect.width < 80f || rect.height < 80f)
            {
                return;
            }

            Color previous = GUI.color;
            try
            {
                GUI.color = new Color(0.025f, 0.03f, 0.025f, 1f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);

                Color grid = new Color(
                    settings.Color.r,
                    settings.Color.g,
                    settings.Color.b,
                    0.14f);
                for (int i = 1; i < 6; i++)
                {
                    float x = rect.x + rect.width * i / 6f;
                    float y = rect.y + rect.height * i / 6f;
                    Fill(new Rect(x, rect.y, 1f, rect.height), grid);
                    Fill(new Rect(rect.x, y, rect.width, 1f), grid);
                }

                float baseSize = Mathf.Clamp(
                    Mathf.Min(rect.width, rect.height) * 0.16f,
                    14f,
                    80f) * Mathf.Clamp(settings.Size, 0.4f, 2.5f);
                Color enemy = settings.Color;
                enemy.a *= Mathf.Clamp01(settings.Opacity);
                Color locked = settings.LockedColor;
                locked.a *= Mathf.Clamp01(settings.Opacity);

                Color enemyGround = settings.EnemyGroundColor;
                enemyGround.a *= Mathf.Clamp01(settings.Opacity);
                Color friendly = settings.FriendlyColor;
                friendly.a *= Mathf.Clamp01(settings.Opacity);
                DrawMarker(
                    new Vector2(
                        rect.x + rect.width * 0.30f,
                        rect.y + rect.height * 0.36f),
                    baseSize,
                    settings.EnemyShape,
                    enemy,
                    settings.Thickness,
                    settings.Gap);
                DrawMarker(
                    new Vector2(
                        rect.x + rect.width * 0.62f,
                        rect.y + rect.height * 0.36f),
                    baseSize,
                    settings.EnemyGroundShape,
                    enemyGround,
                    settings.Thickness,
                    settings.Gap);
                DrawMarker(
                    new Vector2(
                        rect.x + rect.width * 0.30f,
                        rect.y + rect.height * 0.66f),
                    baseSize,
                    settings.FriendlyGroundShape,
                    friendly,
                    settings.Thickness,
                    settings.Gap);
                DrawMarker(
                    new Vector2(
                        rect.x + rect.width * 0.62f,
                        rect.y + rect.height * 0.66f),
                    baseSize * 1.08f,
                    settings.LockedShape,
                    locked,
                    settings.Thickness * 1.1f,
                    settings.Gap);

                if (settings.ShowHitmarker)
                {
                    float hitSize = Mathf.Clamp(
                        Mathf.Min(rect.width, rect.height) * 0.035f,
                        6f,
                        18f) * Mathf.Max(0.2f, settings.HitmarkerSize);
                    Color hit = settings.HitmarkerColor;
                    hit.a *= Mathf.Clamp01(settings.HitmarkerOpacity);
                    FillOutline(
                        new Rect(
                            rect.x + rect.width * 0.5f - hitSize * 0.5f,
                            rect.y + rect.height * 0.5f - hitSize * 0.5f,
                            hitSize,
                            hitSize),
                        Mathf.Max(1f, settings.HitmarkerThickness),
                        hit);
                }
            }
            finally
            {
                GUI.color = previous;
            }
        }

        public static string DisplayName(CoffinMarkerShape shape)
        {
            switch (shape)
            {
                case CoffinMarkerShape.SplitGate:
                    return "Split Gate";
                case CoffinMarkerShape.DiamondGate:
                    return "Diamond Gate";
                case CoffinMarkerShape.CornerLock:
                    return "Corner Lock";
                case CoffinMarkerShape.ChevronLock:
                    return "Chevron Lock";
                case CoffinMarkerShape.FourDotGate:
                    return "Four Dot Gate";
                case CoffinMarkerShape.CircleGate:
                    return "Circle Gate";
                case CoffinMarkerShape.ReconBox:
                    return "Recon Box";
                case CoffinMarkerShape.TBracket:
                    return "T-Bracket";
                case CoffinMarkerShape.CrosshairGate:
                    return "Crosshair Gate";
                case CoffinMarkerShape.TwinDiamond:
                    return "Twin Diamond";
                case CoffinMarkerShape.SegmentedRing:
                    return "Segmented Ring";
                case CoffinMarkerShape.TrackBracket:
                    return "Track Bracket";
                case CoffinMarkerShape.TreadGate:
                    return "Tread Gate";
                case CoffinMarkerShape.GroundDiamond:
                    return "Ground Diamond";
                case CoffinMarkerShape.SieveGate:
                    return "Sieve Gate";
                case CoffinMarkerShape.LowProfileCross:
                    return "Low-Profile Cross";
                case CoffinMarkerShape.VehicleBox:
                    return "Vehicle Box";
                case CoffinMarkerShape.ReconLadder:
                    return "Recon Ladder";
                case CoffinMarkerShape.SplitTrack:
                    return "Split Track";
                case CoffinMarkerShape.AnchorGate:
                    return "Anchor Gate";
                default:
                    return "Gate";
            }
        }

        private static void DrawGate(
            Vector2 center,
            float half,
            float arm,
            float gap,
            float thickness,
            Color color)
        {
            float inset = half * gap;
            float x0 = center.x - half + inset;
            float x1 = center.x + half - inset;
            float y0 = center.y - half + inset;
            float y1 = center.y + half - inset;
            DrawBracket(x0, y0, 1f, 1f, arm, thickness, color);
            DrawBracket(x1, y0, -1f, 1f, arm, thickness, color);
            DrawBracket(x0, y1, 1f, -1f, arm, thickness, color);
            DrawBracket(x1, y1, -1f, -1f, arm, thickness, color);
            DrawCenterDot(center, thickness * 1.6f, color);
        }

        private static void DrawSplitGate(
            Vector2 center,
            float half,
            float arm,
            float thickness,
            Color color)
        {
            DrawSplitBracket(center, half, arm, thickness, color, -1f);
            DrawSplitBracket(center, half, arm, thickness, color, 1f);
            DrawCenterDot(center, thickness * 1.5f, color);
        }

        private static void DrawDiamondGate(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            Vector2 top = center + new Vector2(0f, -half);
            Vector2 right = center + new Vector2(half, 0f);
            Vector2 bottom = center + new Vector2(0f, half);
            Vector2 left = center + new Vector2(-half, 0f);
            Line(top, right, thickness, color);
            Line(right, bottom, thickness, color);
            Line(bottom, left, thickness, color);
            Line(left, top, thickness, color);
            DrawCenterDot(center, thickness * 1.7f, color);
        }

        private static void DrawCornerLock(
            Vector2 center,
            float half,
            float arm,
            float thickness,
            Color color)
        {
            float x0 = center.x - half;
            float x1 = center.x + half;
            float y0 = center.y - half;
            float y1 = center.y + half;
            DrawBracket(x0, y0, 1f, 1f, arm, thickness, color);
            DrawBracket(x1, y0, -1f, 1f, arm, thickness, color);
            DrawBracket(x0, y1, 1f, -1f, arm, thickness, color);
            DrawBracket(x1, y1, -1f, -1f, arm, thickness, color);
            DrawCenterDot(center, thickness * 2.1f, color);
            DrawDiamond(center, half * 0.34f, thickness, color);
        }

        private static void DrawChevronLock(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            Line(
                center + new Vector2(-half, -half * 0.55f),
                center + new Vector2(-half * 0.25f, 0f),
                thickness,
                color);
            Line(
                center + new Vector2(-half, half * 0.55f),
                center + new Vector2(-half * 0.25f, 0f),
                thickness,
                color);
            Line(
                center + new Vector2(half, -half * 0.55f),
                center + new Vector2(half * 0.25f, 0f),
                thickness,
                color);
            Line(
                center + new Vector2(half, half * 0.55f),
                center + new Vector2(half * 0.25f, 0f),
                thickness,
                color);
            DrawCenterDot(center, thickness * 2f, color);
        }

        private static void DrawFourDotGate(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            float x = half * 0.82f;
            float y = half * 0.82f;
            DrawCenterDot(center + new Vector2(-x, -y), thickness * 2f, color);
            DrawCenterDot(center + new Vector2(x, -y), thickness * 2f, color);
            DrawCenterDot(center + new Vector2(-x, y), thickness * 2f, color);
            DrawCenterDot(center + new Vector2(x, y), thickness * 2f, color);
            DrawCenterDot(center, thickness * 1.4f, color);
        }

        private static void DrawCircleGate(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            DrawCircle(center, half, 20, thickness, color);
            DrawCircle(center, half * 0.34f, 12, thickness * 0.8f, color);
            DrawCenterDot(center, thickness * 1.8f, color);
            DrawTick(center, half, 0f, half * 0.2f, thickness, color);
            DrawTick(center, half, 90f, half * 0.2f, thickness, color);
            DrawTick(center, half, 180f, half * 0.2f, thickness, color);
            DrawTick(center, half, 270f, half * 0.2f, thickness, color);
        }

        private static void DrawReconBox(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            FillOutline(
                new Rect(
                    center.x - half,
                    center.y - half,
                    half * 2f,
                    half * 2f),
                thickness,
                color);
            Line(
                center + new Vector2(-half * 0.55f, 0f),
                center + new Vector2(half * 0.55f, 0f),
                thickness,
                color);
            Line(
                center + new Vector2(0f, -half * 0.55f),
                center + new Vector2(0f, half * 0.55f),
                thickness,
                color);
            DrawCenterDot(center, thickness * 1.6f, color);
        }

        private static void DrawTBracket(
            Vector2 center,
            float half,
            float arm,
            float thickness,
            Color color)
        {
            Line(
                center + new Vector2(-half, -half * 0.55f),
                center + new Vector2(half, -half * 0.55f),
                thickness,
                color);
            Line(
                center + new Vector2(0f, -half * 0.55f),
                center + new Vector2(0f, half * 0.55f),
                thickness,
                color);
            Line(
                center + new Vector2(-half * 0.72f, half * 0.35f),
                center + new Vector2(half * 0.72f, half * 0.35f),
                thickness,
                color);
            DrawCenterDot(center, thickness * 1.8f, color);
        }

        private static void DrawCrosshairGate(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            Line(
                center + new Vector2(-half, 0f),
                center + new Vector2(-half * 0.28f, 0f),
                thickness,
                color);
            Line(
                center + new Vector2(half * 0.28f, 0f),
                center + new Vector2(half, 0f),
                thickness,
                color);
            Line(
                center + new Vector2(0f, -half),
                center + new Vector2(0f, -half * 0.28f),
                thickness,
                color);
            Line(
                center + new Vector2(0f, half * 0.28f),
                center + new Vector2(0f, half),
                thickness,
                color);
            DrawCircle(center, half * 0.52f, 16, thickness * 0.8f, color);
            DrawCenterDot(center, thickness * 1.7f, color);
        }

        private static void DrawTwinDiamond(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            DrawDiamond(center, half, thickness, color);
            DrawDiamond(center, half * 0.55f, thickness * 0.85f, color);
            DrawCenterDot(center, thickness * 1.8f, color);
        }

        private static void DrawSegmentedRing(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f;
                Vector2 a = center + new Vector2(
                    Mathf.Cos(angle * Mathf.Deg2Rad),
                    Mathf.Sin(angle * Mathf.Deg2Rad)) * half;
                Vector2 b = center + new Vector2(
                    Mathf.Cos((angle + 28f) * Mathf.Deg2Rad),
                    Mathf.Sin((angle + 28f) * Mathf.Deg2Rad)) * half;
                Line(a, b, thickness, color);
            }

            DrawCenterDot(center, thickness * 1.8f, color);
        }

        private static void DrawTrackBracket(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            Line(
                center + new Vector2(-half, -half * 0.55f),
                center + new Vector2(-half * 0.35f, -half * 0.55f),
                thickness,
                color);
            Line(
                center + new Vector2(half * 0.35f, -half * 0.55f),
                center + new Vector2(half, -half * 0.55f),
                thickness,
                color);
            Line(
                center + new Vector2(-half, half * 0.55f),
                center + new Vector2(-half * 0.35f, half * 0.55f),
                thickness,
                color);
            Line(
                center + new Vector2(half * 0.35f, half * 0.55f),
                center + new Vector2(half, half * 0.55f),
                thickness,
                color);
            Line(
                center + new Vector2(-half * 0.7f, -half * 0.3f),
                center + new Vector2(-half * 0.7f, half * 0.3f),
                thickness,
                color);
            Line(
                center + new Vector2(half * 0.7f, -half * 0.3f),
                center + new Vector2(half * 0.7f, half * 0.3f),
                thickness,
                color);
            DrawCenterDot(center, thickness * 1.8f, color);
        }

        private static void DrawTreadGate(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            float left = center.x - half * 0.85f;
            float right = center.x + half * 0.85f;
            FillOutline(
                new Rect(
                    center.x - half,
                    center.y - half * 0.55f,
                    half * 2f,
                    half * 1.1f),
                thickness,
                color);
            for (int i = 0; i < 4; i++)
            {
                float y = center.y - half * 0.4f + i * half * 0.26f;
                Line(
                    new Vector2(left - half * 0.2f, y),
                    new Vector2(left + half * 0.12f, y),
                    thickness,
                    color);
                Line(
                    new Vector2(right - half * 0.12f, y),
                    new Vector2(right + half * 0.2f, y),
                    thickness,
                    color);
            }

            DrawCenterDot(center, thickness * 1.7f, color);
        }

        private static void DrawGroundDiamond(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            Vector2 top = center + new Vector2(0f, -half);
            Vector2 right = center + new Vector2(half, 0f);
            Vector2 bottom = center + new Vector2(0f, half * 0.72f);
            Vector2 left = center + new Vector2(-half, 0f);
            Line(top, right, thickness, color);
            Line(right, bottom, thickness, color);
            Line(bottom, left, thickness, color);
            Line(left, top, thickness, color);
            Line(
                center + new Vector2(-half * 1.25f, half * 0.85f),
                center + new Vector2(half * 1.25f, half * 0.85f),
                thickness,
                color);
            DrawCenterDot(center, thickness * 1.8f, color);
        }

        private static void DrawSieveGate(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            DrawCircle(center, half, 18, thickness, color);
            for (int i = 0; i < 4; i++)
            {
                float angle = (45f + i * 90f) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(
                    Mathf.Cos(angle),
                    Mathf.Sin(angle));
                DrawCenterDot(
                    center + direction * half * 0.62f,
                    thickness * 1.7f,
                    color);
            }

            DrawCenterDot(center, thickness * 1.5f, color);
        }

        private static void DrawLowProfileCross(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            Line(
                center + new Vector2(-half, 0f),
                center + new Vector2(-half * 0.25f, 0f),
                thickness,
                color);
            Line(
                center + new Vector2(half * 0.25f, 0f),
                center + new Vector2(half, 0f),
                thickness,
                color);
            Line(
                center + new Vector2(0f, -half * 0.55f),
                center + new Vector2(0f, -half * 0.16f),
                thickness,
                color);
            Line(
                center + new Vector2(0f, half * 0.16f),
                center + new Vector2(0f, half * 0.55f),
                thickness,
                color);
            DrawBracket(
                center.x - half * 0.85f,
                center.y - half * 0.42f,
                1f,
                1f,
                half * 0.22f,
                thickness,
                color);
            DrawBracket(
                center.x + half * 0.85f,
                center.y + half * 0.42f,
                -1f,
                -1f,
                half * 0.22f,
                thickness,
                color);
        }

        private static void DrawVehicleBox(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            FillOutline(
                new Rect(
                    center.x - half,
                    center.y - half * 0.62f,
                    half * 2f,
                    half * 1.24f),
                thickness,
                color);
            for (int i = 1; i <= 2; i++)
            {
                float x = center.x - half + half * 2f * i / 3f;
                Line(
                    new Vector2(x, center.y - half * 0.62f),
                    new Vector2(x, center.y + half * 0.62f),
                    thickness * 0.75f,
                    color);
            }

            DrawCenterDot(center, thickness * 1.7f, color);
        }

        private static void DrawReconLadder(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            float x = center.x + half * 0.72f;
            Line(
                new Vector2(x, center.y - half),
                new Vector2(x, center.y + half),
                thickness,
                color);
            for (int i = 0; i < 5; i++)
            {
                float y = center.y - half + half * 2f * i / 4f;
                Line(
                    new Vector2(x - half * 0.28f, y),
                    new Vector2(x + half * 0.28f, y),
                    thickness * 0.8f,
                    color);
            }

            DrawBracket(
                center.x - half * 0.65f,
                center.y - half * 0.5f,
                1f,
                1f,
                half * 0.45f,
                thickness,
                color);
            DrawBracket(
                center.x - half * 0.65f,
                center.y + half * 0.5f,
                1f,
                -1f,
                half * 0.45f,
                thickness,
                color);
            DrawCenterDot(
                new Vector2(center.x - half * 0.2f, center.y),
                thickness * 1.6f,
                color);
        }

        private static void DrawSplitTrack(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            DrawSplitBracket(center, half, half * 0.35f, thickness, color, -1f);
            DrawSplitBracket(center, half, half * 0.35f, thickness, color, 1f);
            Line(
                center + new Vector2(-half * 0.65f, -half * 0.25f),
                center + new Vector2(-half * 0.25f, -half * 0.25f),
                thickness,
                color);
            Line(
                center + new Vector2(half * 0.25f, -half * 0.25f),
                center + new Vector2(half * 0.65f, -half * 0.25f),
                thickness,
                color);
            Line(
                center + new Vector2(-half * 0.65f, half * 0.25f),
                center + new Vector2(-half * 0.25f, half * 0.25f),
                thickness,
                color);
            Line(
                center + new Vector2(half * 0.25f, half * 0.25f),
                center + new Vector2(half * 0.65f, half * 0.25f),
                thickness,
                color);
            DrawCenterDot(center, thickness * 1.7f, color);
        }

        private static void DrawAnchorGate(
            Vector2 center,
            float half,
            float thickness,
            Color color)
        {
            Line(
                center + new Vector2(-half * 0.85f, -half * 0.55f),
                center + new Vector2(half * 0.85f, -half * 0.55f),
                thickness,
                color);
            Line(
                center + new Vector2(0f, -half * 0.55f),
                center + new Vector2(0f, half * 0.75f),
                thickness,
                color);
            Line(
                center + new Vector2(-half * 0.55f, half * 0.2f),
                center + new Vector2(0f, half * 0.75f),
                thickness,
                color);
            Line(
                center + new Vector2(half * 0.55f, half * 0.2f),
                center + new Vector2(0f, half * 0.75f),
                thickness,
                color);
            DrawCircle(
                center + new Vector2(0f, -half * 0.72f),
                half * 0.16f,
                10,
                thickness,
                color);
            DrawCenterDot(center, thickness * 1.5f, color);
        }

        private static void DrawSplitBracket(
            Vector2 center,
            float half,
            float arm,
            float thickness,
            Color color,
            float direction)
        {
            float x = center.x + half * direction;
            float y0 = center.y - half;
            float y1 = center.y + half;
            float inner = Mathf.Min(arm, half * 0.7f);
            Line(
                new Vector2(x, y0),
                new Vector2(x, y0 + inner),
                thickness,
                color);
            Line(
                new Vector2(x, y1),
                new Vector2(x, y1 - inner),
                thickness,
                color);
            Line(
                new Vector2(x, y0),
                new Vector2(x - arm * direction, y0),
                thickness,
                color);
            Line(
                new Vector2(x, y1),
                new Vector2(x - arm * direction, y1),
                thickness,
                color);
        }

        private static void DrawBracket(
            float x,
            float y,
            float horizontal,
            float vertical,
            float arm,
            float thickness,
            Color color)
        {
            Line(
                new Vector2(x, y),
                new Vector2(x + arm * horizontal, y),
                thickness,
                color);
            Line(
                new Vector2(x, y),
                new Vector2(x, y + arm * vertical),
                thickness,
                color);
        }

        private static void DrawDiamond(
            Vector2 center,
            float size,
            float thickness,
            Color color)
        {
            Vector2 top = center + new Vector2(0f, -size);
            Vector2 right = center + new Vector2(size, 0f);
            Vector2 bottom = center + new Vector2(0f, size);
            Vector2 left = center + new Vector2(-size, 0f);
            Line(top, right, thickness, color);
            Line(right, bottom, thickness, color);
            Line(bottom, left, thickness, color);
            Line(left, top, thickness, color);
        }

        private static void DrawCenterDot(
            Vector2 center,
            float radius,
            Color color)
        {
            float size = Mathf.Max(2f, radius * 2f);
            Fill(
                new Rect(
                    center.x - size * 0.5f,
                    center.y - size * 0.5f,
                    size,
                    size),
                color);
        }

        private static void DrawCircle(
            Vector2 center,
            float radius,
            int segments,
            float thickness,
            Color color)
        {
            segments = Mathf.Clamp(segments, 8, 64);
            Vector2 previous = center + new Vector2(radius, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Vector2 current = center + new Vector2(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius);
                Line(previous, current, thickness, color);
                previous = current;
            }
        }

        private static void DrawTick(
            Vector2 center,
            float radius,
            float angle,
            float length,
            float thickness,
            Color color)
        {
            float radians = angle * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(
                Mathf.Cos(radians),
                Mathf.Sin(radians));
            Line(
                center + direction * radius,
                center + direction * (radius + length),
                thickness,
                color);
        }

        private static void FillOutline(
            Rect rect,
            float thickness,
            Color color)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Fill(
                new Rect(
                    rect.x,
                    rect.yMax - thickness,
                    rect.width,
                    thickness),
                color);
            Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
            Fill(
                new Rect(
                    rect.xMax - thickness,
                    rect.y,
                    thickness,
                    rect.height),
                color);
        }

        private static void Line(
            Vector2 a,
            Vector2 b,
            float thickness,
            Color color)
        {
            Vector2 delta = b - a;
            float length = delta.magnitude;
            if (length < 0.01f)
            {
                return;
            }

            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            Matrix4x4 previous = GUI.matrix;
            Color previousColor = GUI.color;
            try
            {
                GUIUtility.RotateAroundPivot(angle, a);
                GUI.color = color;
                GUI.DrawTexture(
                    new Rect(
                        a.x,
                        a.y - thickness * 0.5f,
                        length,
                        Mathf.Max(1f, thickness)),
                    Texture2D.whiteTexture);
            }
            finally
            {
                GUI.matrix = previous;
                GUI.color = previousColor;
            }
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
