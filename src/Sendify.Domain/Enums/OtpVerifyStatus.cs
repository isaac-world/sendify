namespace Sendify.Domain.Enums;

public enum OtpVerifyStatus
{
    Success = 1,
    Expired = 2,
    Incorrect = 3,
    Locked = 4,
    AlreadyUsed = 5,
}
