using System.Net;
using Lantern.Api.Logging;
using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Lantern.Api.Exceptions;

// Only the failures a caller can legitimately trigger get mapped to a response. Anything else (storage, unexpected
// bugs) is a hard stop: TryHandleAsync returns false and it becomes a real, unhandled 500.
internal sealed class ProblemExceptionHandler(ILogger<ProblemExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        if (exception is not LanternException failure)
        {
            return false;
        }

        var (status, code, title, detail) = Describe(failure);

        switch (failure.Code)
        {
            case LanternErrorCode.AlreadyRegistered:
                Log.AlreadyRegistered(logger);
                break;
            case LanternErrorCode.CodeWrong
            or LanternErrorCode.CodeExpired
            or LanternErrorCode.CodeTooSoon
            or LanternErrorCode.CodeAttemptsUsed
            or LanternErrorCode.ProofRequired
            or LanternErrorCode.EmailNotSent
            or LanternErrorCode.EmailNotVerified:
                Log.CodeRefused(logger, failure.Code);
                break;
            case LanternErrorCode.InvalidRequest:
                Log.RegistrationInvalid(logger, failure.Message);
                break;
        }

        httpContext.Response.StatusCode = (int)status;
        httpContext.Response.ContentType = "application/problem+json";

        var details = new ProblemDetails
        {
            Status = (int)status,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path,
        };
        details.Extensions["code"] = code;

        await httpContext.Response.WriteAsJsonAsync(details, cancellationToken);

        return true;
    }

    // The wire codes are part of the API contract: never rename one once released.
    private static (HttpStatusCode Status, string Code, string Title, string Detail) Describe(LanternException failure) =>
        failure.Code switch
        {
            LanternErrorCode.AlreadyRegistered => (HttpStatusCode.Conflict, "already-registered", "Already registered", "This account is already registered."),
            LanternErrorCode.NotRegistered => (HttpStatusCode.NotFound, "not-registered", "Not registered", "This account has not registered yet."),
            // Static, developer-authored validation text meant for the caller; nothing else may reach the response.
            LanternErrorCode.InvalidRequest => (HttpStatusCode.BadRequest, "invalid-registration", "Invalid registration", failure.Message),
            LanternErrorCode.CallerNotIdentified => (HttpStatusCode.Unauthorized, "caller-not-identified", "Not signed in", "The token does not identify a caller."),
            LanternErrorCode.ChildNotFound => (HttpStatusCode.NotFound, "child-not-found", "Child not found", "No such child in this family."),
            LanternErrorCode.FamilyNotFound => (HttpStatusCode.NotFound, "family-not-found", "Family not found", "No such family."),
            LanternErrorCode.ChapterNotFound => (HttpStatusCode.NotFound, "chapter-not-found", "Chapter not found", "No such chapter for this child."),
            LanternErrorCode.PlanNotFound => (HttpStatusCode.NotFound, "plan-not-found", "Plan not found", "This chapter has no plan yet."),
            LanternErrorCode.CheckNotFound => (HttpStatusCode.NotFound, "check-not-found", "Check not found", "No such check for this child."),
            LanternErrorCode.CheckOutOfStep => (HttpStatusCode.Conflict, "check-out-of-step", "Check out of step", "This check is not at the step before this one."),
            LanternErrorCode.ConceptNotFound => (HttpStatusCode.NotFound, "concept-not-found", "Concept not found", "No such concept in this chapter's plan."),
            LanternErrorCode.MediaNotFound => (HttpStatusCode.NotFound, "media-not-found", "Media not found", "This concept has no such media."),
            LanternErrorCode.InvalidSearch => (HttpStatusCode.BadRequest, "invalid-search", "Invalid search", "The search text must be at most 64 characters."),
            LanternErrorCode.SubjectNotFound => (HttpStatusCode.NotFound, "subject-not-found", "Subject not found", "No such subject for this child."),
            LanternErrorCode.ChildLimitReached => (HttpStatusCode.Conflict, "child-limit-reached", "Child limit reached", "A family holds at most six children."),
            LanternErrorCode.ChapterNotPlanned => (HttpStatusCode.Conflict, "chapter-not-planned", "Chapter not planned", "Plan this chapter first."),
            LanternErrorCode.ConceptsAllDone => (HttpStatusCode.Conflict, "concepts-all-done", "Every concept is done", "Every concept of this plan is already done."),
            LanternErrorCode.ChildIdTaken => (HttpStatusCode.Conflict, "child-id-taken", "Child id taken", "A child with this id already exists."),
            LanternErrorCode.ChildDeleting => (HttpStatusCode.Conflict, "child-deleting", "Child is being deleted", "This child is being deleted."),
            LanternErrorCode.FamilyIdTaken => (HttpStatusCode.Conflict, "family-id-taken", "Family id taken", "A family with this id already exists."),
            LanternErrorCode.ClassNotAvailable => (HttpStatusCode.BadRequest, "class-not-available", "Class not available", "Lantern does not have books for this Class on the Family's Board yet."),
            LanternErrorCode.ContentNotReady => (HttpStatusCode.Conflict, "content-not-ready", "Content not ready", "This Class's books are not available yet."),
            LanternErrorCode.InvalidPage => (HttpStatusCode.BadRequest, "invalid-page", "Invalid page", "The limit must be 1 to 100 and the cursor must be one this API returned."),
            LanternErrorCode.CodeWrong => (HttpStatusCode.BadRequest, "code-wrong", "Wrong code", "That code is not right."),
            LanternErrorCode.CodeTooSoon => (HttpStatusCode.TooManyRequests, "code-too-soon", "Too soon", "Wait a minute before asking for another code."),
            LanternErrorCode.CodeAttemptsUsed => (HttpStatusCode.TooManyRequests, "code-attempts-used", "Too many tries", "Too many tries. Ask for a new code and wait a minute."),
            LanternErrorCode.CodeExpired => (HttpStatusCode.Gone, "code-expired", "Code expired", "That code has expired. Ask for a new one."),
            LanternErrorCode.ProofRequired => (HttpStatusCode.Forbidden, "proof-required", "Code required", "This needs a code from your email. Ask for a new one."),
            LanternErrorCode.EmailNotSent => (HttpStatusCode.BadGateway, "email-not-sent", "Email not sent", "The email could not be sent. Try again in a minute."),
            LanternErrorCode.EmailNotVerified => (HttpStatusCode.Forbidden, "email-not-verified", "Email not verified", "The email on this Google account is not verified."),
            _ => throw new InvalidOperationException($"No problem mapping for {failure.Code}."),
        };
}
