using FluentValidation;
using FreshFruitMS.Application.Behaviors;
using MediatR;

namespace FreshFruitMS.UnitTests;

public sealed class ValidationBehaviorTests
{
    [Fact]
    public async Task Invalid_request_throws_before_handler_runs()
    {
        var behavior = new ValidationBehavior<TestRequest, string>(
            [new TestRequestValidator()]);
        var handlerCalled = false;
        RequestHandlerDelegate<string> next = () =>
        {
            handlerCalled = true;
            return Task.FromResult("handled");
        };

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            behavior.Handle(new TestRequest(string.Empty), next, CancellationToken.None));

        Assert.False(handlerCalled);
        Assert.Single(exception.Errors);
    }

    [Fact]
    public async Task Valid_request_continues_to_handler()
    {
        var behavior = new ValidationBehavior<TestRequest, string>(
            [new TestRequestValidator()]);
        RequestHandlerDelegate<string> next = () => Task.FromResult("handled");

        var result = await behavior.Handle(
            new TestRequest("valid"),
            next,
            CancellationToken.None);

        Assert.Equal("handled", result);
    }

    private sealed record TestRequest(string Value);

    private sealed class TestRequestValidator : AbstractValidator<TestRequest>
    {
        public TestRequestValidator()
        {
            RuleFor(request => request.Value).NotEmpty();
        }
    }
}
