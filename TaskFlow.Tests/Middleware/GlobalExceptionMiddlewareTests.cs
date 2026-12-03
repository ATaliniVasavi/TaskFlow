using System.Security.Authentication;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using TaskFlow.API.Middleware;
using TaskFlow.CoreModels;

namespace TaskFlow.Tests.Middleware;

[TestFixture]
public sealed class GlobalExceptionMiddlewareTests
{
    [TestCase(typeof(KeyNotFoundException), 404, "The requested item was not found.")]
    [TestCase(typeof(ArgumentException), 400, "The supplied value is invalid.")]
    [TestCase(typeof(AuthenticationException), 401, "Sign in is required.")]
    [TestCase(typeof(UnauthorizedAccessException), 403, "Access is denied.")]
    [TestCase(typeof(InvalidOperationException), 409, "The operation conflicts with current data.")]
    public async Task InvokeAsync_MapsExpectedFailuresToGenericResponse(Type exceptionType, int expectedStatus, string message)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var middleware = new GlobalExceptionMiddleware(
            _ => throw (Exception)Activator.CreateInstance(exceptionType, message)!,
            NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.That(context.Response.StatusCode, Is.EqualTo(expectedStatus));
        context.Response.Body.Position = 0;
        var response = await JsonSerializer.DeserializeAsync<GenericResponse>(context.Response.Body,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.That(response?.Status, Is.False);
        Assert.That(response?.Message, Is.EqualTo(message));
    }

    [Test]
    public async Task InvokeAsync_HidesUnexpectedExceptionDetails()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var middleware = new GlobalExceptionMiddleware(
            _ => throw new Exception("database password or internal SQL details"),
            NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.That(context.Response.StatusCode, Is.EqualTo(StatusCodes.Status500InternalServerError));
        context.Response.Body.Position = 0;
        var response = await JsonSerializer.DeserializeAsync<GenericResponse>(context.Response.Body,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.That(response?.Status, Is.False);
        Assert.That(response?.Message, Is.EqualTo("An unexpected error occurred."));
    }
}
