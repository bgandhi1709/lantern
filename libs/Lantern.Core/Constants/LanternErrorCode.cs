namespace Lantern.Core.Constants;

// Every failure a caller must see. ProblemExceptionHandler maps each to a status and a problem code; a new condition is a
// new member here, never a new exception class.
public enum LanternErrorCode
{
    AlreadyRegistered,
    CallerNotIdentified,
    ChildDeleting,
    ChildIdTaken,
    ChildLimitReached,
    ChapterNotFound,
    ChapterNotPlanned,
    ChildNotFound,
    CheckNotFound,
    CheckOutOfStep,
    CodeAttemptsUsed,
    CodeExpired,
    CodeTooSoon,
    CodeWrong,
    ClassNotAvailable,
    ConceptNotFound,
    ConceptsAllDone,
    ContentNotReady,
    FamilyIdTaken,
    FamilyNotFound,
    InvalidPage,
    InvalidRequest,
    InvalidSearch,
    MediaNotFound,
    EmailNotSent,
    EmailNotVerified,
    NotRegistered,
    PlanNotFound,
    ProofRequired,
    SubjectNotFound,
}
