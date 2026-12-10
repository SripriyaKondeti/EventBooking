namespace EventBooking.Business.Exceptions;

/// <summary>
/// Base class for expected failures of a business rule. The message is safe to show to the user.
/// The API's exception middleware maps each type to an HTTP status and a ProblemDetails body.
/// </summary>
public abstract class BusinessException(string message) : Exception(message);

/// <summary>401: wrong email or password, or an invalid, expired or revoked refresh token.</summary>
public sealed class UnauthorizedException(string message) : BusinessException(message);

/// <summary>404: the item doesn't exist, or the caller isn't allowed to know it exists (e.g. someone else's draft).</summary>
public sealed class NotFoundException(string message) : BusinessException(message);

/// <summary>403: the item exists but the caller doesn't own it.</summary>
public sealed class ForbiddenException(string message = "You are not allowed to do this.") : BusinessException(message);

/// <summary>409: the request clashes with the current state (sold out, already cancelled, changed by someone else).</summary>
public sealed class ConflictException(string message) : BusinessException(message);

/// <summary>400: the input breaks a business rule (dates in the past, capacity below booked seats...).</summary>
public sealed class BusinessRuleException(string message) : BusinessException(message);
