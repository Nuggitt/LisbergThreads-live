using System.ComponentModel.DataAnnotations;

namespace LisbergThreads.Contracts.Authentication;

// Lisberg Studio sessions: a short-lived JWT plus a refresh token that is replaced at every refresh.
public sealed record AppSessionResponse(
    string Token,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt
);

public sealed record RefreshSessionRequest(
    [Required, StringLength(200)] string RefreshToken
);
