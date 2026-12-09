using System.Net;

namespace Fable.Application.Exceptions;

public sealed class BadRequestException(string message):
    AppException(message, HttpStatusCode.BadRequest);