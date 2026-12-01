namespace CampusPulse.Api.Contracts;

public sealed record SimulatedActivityImportResponse(
    string Source,
    int ImportedCount,
    int SkippedCount);
