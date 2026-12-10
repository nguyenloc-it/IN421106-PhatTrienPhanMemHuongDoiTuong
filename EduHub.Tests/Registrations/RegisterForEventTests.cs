using EduHub.Application.Common;
using EduHub.Application.Registrations;
using EduHub.Domain.Abstractions;
using EduHub.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EduHub.Tests.Registrations;

// TODO [Nhiệm vụ 4] Viết các test cho RegisterForEventCommandHandler bằng Moq
// (mock IEventRepository, IRegistrationRepository, IUnitOfWork; ILogger dùng NullLogger<T>.Instance).
// Bỏ thuộc tính Skip khi bắt đầu viết test.
public class RegisterForEventTests
{
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IRegistrationRepository> _registrations = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    private RegisterForEventCommandHandler CreateHandler() =>
        new(_events.Object, _registrations.Object, _uow.Object, NullLogger<RegisterForEventCommandHandler>.Instance);

    [Fact]
    public async Task Register_Valid_AddsAndSavesOnce()
    {
        var ev = Event.Create("Workshop .NET", Guid.NewGuid(), DateTime.UtcNow.AddDays(5), capacity: 10);
        var memberId = Guid.NewGuid();

        _events.Setup(e => e.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev);
        _registrations.Setup(r => r.MemberExistsAsync(memberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _registrations.Setup(r => r.ExistsAsync(memberId, ev.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _registrations.Setup(r => r.CountActiveByEventIdAsync(ev.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var handler = CreateHandler();
        var result = await handler.HandleAsync(new RegisterForEventCommand(memberId, ev.Id));

        Assert.Equal(memberId, result.MemberId);
        Assert.Equal(ev.Id, result.EventId);
        _registrations.Verify(r => r.Add(It.IsAny<Registration>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Register_UnknownEvent_ThrowsNotFound()
    {
        var eventId = Guid.NewGuid();
        var memberId = Guid.NewGuid();

        _events.Setup(e => e.GetByIdAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Event?)null);

        var handler = CreateHandler();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.HandleAsync(new RegisterForEventCommand(memberId, eventId)));

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Register_Duplicate_ThrowsConflict()
    {
        var ev = Event.Create("Workshop .NET", Guid.NewGuid(), DateTime.UtcNow.AddDays(5), capacity: 10);
        var memberId = Guid.NewGuid();

        _events.Setup(e => e.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev);
        _registrations.Setup(r => r.MemberExistsAsync(memberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _registrations.Setup(r => r.ExistsAsync(memberId, ev.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = CreateHandler();

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.HandleAsync(new RegisterForEventCommand(memberId, ev.Id)));

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Register_WhenFull_ThrowsBusinessRule()
    {
        var ev = Event.Create("Workshop .NET", Guid.NewGuid(), DateTime.UtcNow.AddDays(5), capacity: 2);
        var memberId = Guid.NewGuid();

        _events.Setup(e => e.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev);
        _registrations.Setup(r => r.MemberExistsAsync(memberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _registrations.Setup(r => r.ExistsAsync(memberId, ev.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _registrations.Setup(r => r.CountActiveByEventIdAsync(ev.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        var handler = CreateHandler();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.HandleAsync(new RegisterForEventCommand(memberId, ev.Id)));

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}