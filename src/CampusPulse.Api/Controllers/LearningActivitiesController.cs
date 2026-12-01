using CampusPulse.Api.Contracts;
using CampusPulse.Api.Models;
using CampusPulse.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CampusPulse.Api.Controllers;

[ApiController]
[Route("api/courses/{courseId:guid}/activities")]
public sealed class LearningActivitiesController(
    ICampusPulseStore store,
    ICourseAccessService courseAccess) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<LearningActivityResponse>>> GetForCourse(
        Guid courseId,
        CancellationToken cancellationToken)
    {
        if (!await courseAccess.CanAccessCourseAsync(courseId, User, cancellationToken))
        {
            return NotFound();
        }

        if (await store.GetCourseAsync(courseId, cancellationToken) is null)
        {
            return NotFound();
        }

        var activities = await store.GetCourseActivitiesAsync(courseId, cancellationToken);
        return Ok(activities.Select(ToResponse).ToArray());
    }

    [HttpPost("import/simulated")]
    public async Task<ActionResult<SimulatedActivityImportResponse>> ImportSimulated(
        Guid courseId,
        SimulatedActivityImportRequest request,
        CancellationToken cancellationToken)
    {
        if (!await courseAccess.CanAccessCourseAsync(courseId, User, cancellationToken))
        {
            return NotFound();
        }

        var items = request.Events.Select(activity => new SimulatedActivityImportItem(
            activity.StudentId!.Value,
            activity.ExternalEventId,
            activity.ActivityType,
            activity.ResourceTitle,
            activity.OccurredAtUtc!.Value)).ToArray();

        var result = await store.ImportSimulatedActivitiesAsync(courseId, items, cancellationToken);
        return result.Status switch
        {
            SimulatedActivityImportStatus.Imported => Ok(new SimulatedActivityImportResponse(
                LearningActivity.SimulationSource,
                result.ImportedCount,
                result.SkippedCount)),
            SimulatedActivityImportStatus.CourseNotFound => NotFound("Course was not found."),
            SimulatedActivityImportStatus.StudentNotEnrolled => Conflict(
                $"Student {result.StudentId} is not enrolled in this course; no activities were imported."),
            _ => throw new InvalidOperationException($"Unexpected import status: {result.Status}.")
        };
    }

    [HttpPost("import/simulated-canvas")]
    [Obsolete("Use the platform-neutral import/simulated route.")]
    public Task<ActionResult<SimulatedActivityImportResponse>> ImportSimulatedCanvas(
        Guid courseId,
        SimulatedActivityImportRequest request,
        CancellationToken cancellationToken) =>
        ImportSimulated(courseId, request, cancellationToken);

    private static LearningActivityResponse ToResponse(LearningActivity activity) =>
        new(
            activity.Id,
            activity.StudentId,
            activity.CourseId,
            activity.ExternalEventId,
            activity.ActivityType,
            activity.ResourceTitle,
            new DateTimeOffset(activity.OccurredAtUtc, TimeSpan.Zero),
            activity.ImportedAtUtc,
            activity.Source == LearningActivity.LegacySimulatedCanvasSource
                ? LearningActivity.SimulationSource
                : activity.Source);
}
