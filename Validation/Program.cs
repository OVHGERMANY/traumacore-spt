using TraumaCore;

var tests = new (string Name, Action Run)[]
{
    ("cervical intersection is not brain death", CervicalIntersectionIsNotBrainDeath),
    ("actual brain intersection remains immediately fatal", BrainIntersectionRemainsFatal),
    ("low cervical graze is partial and non-respiratory", LowCervicalGraze),
    ("centered cervical hit can be complete without brain death", CenteredCervicalHit),
    ("high cervical catastrophic injury impairs respiration", HighCervicalRespiration),
    ("thoracic injury never claims respiratory loss", ThoracicDoesNotImpairRespiration),
    ("painkillers do not restore spinal motor function", PainkillersDoNotRestoreMotorFunction),
    ("respiratory failure applies a rate rather than a death schedule", RespiratoryFailureIsRateBased),
    ("severity is monotonic with centrality", SeverityIsMonotonic),
    ("invalid inputs fail closed", InvalidInputsFailClosed),
    ("standalone armor uses the nullable owner accessor", StandaloneArmorUsesNullableOwner)
};

var failures = 0;
foreach (var test in tests)
{
    try
    {
        test.Run();
        Console.WriteLine("PASS " + test.Name);
    }
    catch (Exception exception)
    {
        failures++;
        Console.Error.WriteLine("FAIL " + test.Name + ": " + exception.Message);
    }
}

Console.WriteLine($"{tests.Length - failures}/{tests.Length} tests passed");
return failures == 0 ? 0 : 1;

static void CervicalIntersectionIsNotBrainDeath()
{
    Require(!NeurologicalInjuryPolicy.RequiresImmediateBrainDeath(
        brainIntersection: false,
        cervicalSpineIntersection: true),
        "cervical injury was aliased back to brain death");
}

static void BrainIntersectionRemainsFatal()
{
    Require(NeurologicalInjuryPolicy.RequiresImmediateBrainDeath(
        brainIntersection: true,
        cervicalSpineIntersection: true),
        "actual brain intersection lost its fatal path");
}

static void LowCervicalGraze()
{
    var result = SpinalInjuryCalculator.Assess(
        SpinalInjuryRegion.Cervical, 0.35f, 1f, 55f, 35f);
    Require(result.Severity == SpinalInjurySeverity.Partial, "graze was overclassified");
    RequireNear(result.RespiratoryImpairment, 0f, "low cervical respiration");
    Require(result.MotorMultiplier < 1f, "partial injury caused no motor loss");
}

static void CenteredCervicalHit()
{
    var result = SpinalInjuryCalculator.Assess(
        SpinalInjuryRegion.Cervical, 0.45f, 0f, 55f, 35f);
    Require(result.Severity == SpinalInjurySeverity.Complete,
        "centered cervical injury did not resolve independently");
    RequireNear(result.RespiratoryImpairment, 0f, "lower cervical respiration");
}

static void HighCervicalRespiration()
{
    var result = SpinalInjuryCalculator.Assess(
        SpinalInjuryRegion.Cervical, 0.90f, 0f, 90f, 80f);
    Require(result.Severity == SpinalInjurySeverity.Catastrophic,
        "high-energy high-cervical injury was underclassified");
    RequireNear(result.RespiratoryImpairment, 1f, "catastrophic respiration");
}

static void ThoracicDoesNotImpairRespiration()
{
    var result = SpinalInjuryCalculator.Assess(
        SpinalInjuryRegion.Thoracic, 0.95f, 0f, 100f, 90f);
    RequireNear(result.RespiratoryImpairment, 0f, "thoracic respiration");
}

static void PainkillersDoNotRestoreMotorFunction()
{
    var withoutPainkiller = SpinalInjuryCalculator.ResolveMotorMultiplier(
        SpinalInjuryRegion.Cervical, SpinalInjurySeverity.Complete, false);
    var withPainkiller = SpinalInjuryCalculator.ResolveMotorMultiplier(
        SpinalInjuryRegion.Cervical, SpinalInjurySeverity.Complete, true);
    RequireNear(withPainkiller, withoutPainkiller, "painkiller motor result");
    Require(withPainkiller < 1f, "painkiller restored neurological motor function");
}

static void RespiratoryFailureIsRateBased()
{
    RequireNear(SpinalInjuryCalculator.ResolveRespiratoryDamagePerSecond(0f), 0f,
        "zero impairment rate");
    RequireNear(SpinalInjuryCalculator.ResolveRespiratoryDamagePerSecond(1f), 12f,
        "maximum impairment rate");
}

static void SeverityIsMonotonic()
{
    var edge = SpinalInjuryCalculator.Assess(
        SpinalInjuryRegion.Cervical, 0.8f, 0.9f, 65f, 45f);
    var center = SpinalInjuryCalculator.Assess(
        SpinalInjuryRegion.Cervical, 0.8f, 0.1f, 65f, 45f);
    Require(center.TraumaScore > edge.TraumaScore, "centrality reduced trauma score");
    Require(center.Severity >= edge.Severity, "centrality reduced severity");
}

static void InvalidInputsFailClosed()
{
    var result = SpinalInjuryCalculator.Assess(
        SpinalInjuryRegion.Cervical, float.NaN, 0f, 50f, 30f);
    Require(!result.IsInjury, "non-finite input created an injury state");
}

static void StandaloneArmorUsesNullableOwner()
{
    const string resourceName = "TraumaCore.Validation.CustomArmorPenetrationPatch.cs";
    using Stream stream = typeof(SpinalInjuryCalculator).Assembly
        .GetManifestResourceStream(resourceName)
        ?? throw new InvalidOperationException("embedded armor patch source is missing");
    using var reader = new StreamReader(stream);
    string source = reader.ReadToEnd();

    Require(source.Contains(
            "armor.Item.Owner is Player.PlayerInventoryController inventory",
            StringComparison.Ordinal),
        "armor wearer fallback does not use Item.Owner");
    Require(!source.Contains("armor.Item.Parent", StringComparison.Ordinal),
        "armor wearer fallback still reads the throwing Item.Parent property");
}

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

static void RequireNear(float actual, float expected, string label)
{
    if (Math.Abs(actual - expected) > 0.000001f)
        throw new InvalidOperationException($"{label}: expected {expected}, got {actual}");
}
