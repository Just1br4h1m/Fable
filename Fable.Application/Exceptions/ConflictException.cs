using System.Net;

namespace Fable.Application.Exceptions;

public sealed class ConflictException(string message):
    AppException(message, HttpStatusCode.Conflict);