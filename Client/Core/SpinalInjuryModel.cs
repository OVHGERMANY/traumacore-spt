using System;

namespace TraumaCore
{
    internal static class NeurologicalInjuryPolicy
    {
        internal static bool RequiresImmediateBrainDeath(
            bool brainIntersection,
            bool cervicalSpineIntersection)
        {
            _ = cervicalSpineIntersection;
            return brainIntersection;
        }
    }

    internal enum SpinalInjuryRegion : byte
    {
        Cervical,
        Thoracic
    }

    internal enum SpinalInjurySeverity : byte
    {
        None,
        Partial,
        Complete,
        Catastrophic
    }

    internal readonly struct SpinalInjuryAssessment
    {
        internal SpinalInjuryAssessment(
            SpinalInjuryRegion region,
            SpinalInjurySeverity severity,
            float level,
            float radialFraction,
            float traumaScore,
            float motorMultiplier,
            float respiratoryImpairment)
        {
            Region = region;
            Severity = severity;
            Level = level;
            RadialFraction = radialFraction;
            TraumaScore = traumaScore;
            MotorMultiplier = motorMultiplier;
            RespiratoryImpairment = respiratoryImpairment;
        }

        internal SpinalInjuryRegion Region { get; }
        internal SpinalInjurySeverity Severity { get; }
        internal float Level { get; }
        internal float RadialFraction { get; }
        internal float TraumaScore { get; }
        internal float MotorMultiplier { get; }
        internal float RespiratoryImpairment { get; }
        internal bool IsInjury => Severity != SpinalInjurySeverity.None;
    }

    internal static class SpinalInjuryCalculator
    {
        private const float CompleteThreshold = 25f;
        private const float CatastrophicThreshold = 65f;
        private const float RespiratoryLevelThreshold = 0.65f;

        internal static SpinalInjuryAssessment Assess(
            SpinalInjuryRegion region,
            float level,
            float radialFraction,
            float bulletDamage,
            float penetrationPower)
        {
            if (!IsFinite(level) || !IsFinite(radialFraction) ||
                !IsFinite(bulletDamage) || !IsFinite(penetrationPower) ||
                bulletDamage < 0f || penetrationPower < 0f)
                return default;

            var resolvedLevel = Clamp01(level);
            var resolvedRadial = Clamp01(radialFraction);
            var centrality = 1f - resolvedRadial;
            var deliveredPotential = bulletDamage * 0.65f + penetrationPower * 0.35f;
            var traumaScore = deliveredPotential * (0.35f + centrality * 0.65f);

            var severity = traumaScore >= CompleteThreshold
                ? SpinalInjurySeverity.Complete
                : SpinalInjurySeverity.Partial;
            if (region == SpinalInjuryRegion.Cervical &&
                resolvedLevel >= RespiratoryLevelThreshold &&
                traumaScore >= CatastrophicThreshold)
                severity = SpinalInjurySeverity.Catastrophic;

            var motorMultiplier = ResolveMotorMultiplier(region, severity);
            var respiratoryImpairment = ResolveRespiratoryImpairment(
                region,
                severity,
                resolvedLevel);

            return new SpinalInjuryAssessment(
                region,
                severity,
                resolvedLevel,
                resolvedRadial,
                traumaScore,
                motorMultiplier,
                respiratoryImpairment);
        }

        internal static float ResolveMotorMultiplier(
            SpinalInjuryRegion region,
            SpinalInjurySeverity severity)
        {
            if (region == SpinalInjuryRegion.Cervical)
            {
                return severity switch
                {
                    SpinalInjurySeverity.Partial => 0.55f,
                    SpinalInjurySeverity.Complete => 0.12f,
                    SpinalInjurySeverity.Catastrophic => 0.03f,
                    _ => 1f
                };
            }

            return severity switch
            {
                SpinalInjurySeverity.Partial => 0.72f,
                SpinalInjurySeverity.Complete => 0.25f,
                SpinalInjurySeverity.Catastrophic => 0.15f,
                _ => 1f
            };
        }

        internal static float ResolveMotorMultiplier(
            SpinalInjuryRegion region,
            SpinalInjurySeverity severity,
            bool painkillerActive)
        {
            _ = painkillerActive;
            return ResolveMotorMultiplier(region, severity);
        }

        internal static float ResolveRespiratoryImpairment(
            SpinalInjuryRegion region,
            SpinalInjurySeverity severity,
            float level)
        {
            if (region != SpinalInjuryRegion.Cervical ||
                level < RespiratoryLevelThreshold)
                return 0f;

            return severity switch
            {
                SpinalInjurySeverity.Partial => 0.15f,
                SpinalInjurySeverity.Complete => 0.60f,
                SpinalInjurySeverity.Catastrophic => 1f,
                _ => 0f
            };
        }

        internal static float ResolveRespiratoryDamagePerSecond(float impairment)
        {
            var resolved = Clamp01(impairment);
            return 12f * resolved * resolved;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static float Clamp01(float value)
        {
            return Math.Max(0f, Math.Min(1f, value));
        }
    }
}
