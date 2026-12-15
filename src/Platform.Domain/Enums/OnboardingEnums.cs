namespace Platform.Domain.Enums;

public enum OnboardingCaseStatus
{
    InProgress,
    Completed
}

public enum OnboardingDocType
{
    ID_PROOF,
    EDUCATION,
    PREV_EMPLOYMENT
}

public enum OnboardingDocStatus
{
    Pending,
    Verified,
    Rejected,
    NotApplicable
}
