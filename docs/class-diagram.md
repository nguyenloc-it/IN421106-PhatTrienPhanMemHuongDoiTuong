\# Sơ đồ lớp sơ bộ (Domain Class Diagram) — EduHub



```mermaid

classDiagram

&#x20;   class Club {

&#x20;       +Guid Id

&#x20;       +string Name

&#x20;       +string Description

&#x20;       +int MaxMembers

&#x20;       +bool IsActive

&#x20;       +DateTime CreatedAt

&#x20;       +Create(name, description, maxMembers) Club

&#x20;       +Deactivate() void

&#x20;       +HasRoom(currentCount) bool

&#x20;   }



&#x20;   class Member {

&#x20;       +Guid Id

&#x20;       +string StudentId

&#x20;       +string FullName

&#x20;       +string Email

&#x20;       +Guid? ClubId

&#x20;       +DateTime JoinedAt

&#x20;       +Create(studentId, fullName, email) Member

&#x20;       +JoinClub(clubId) void

&#x20;   }



&#x20;   class Event {

&#x20;       +Guid Id

&#x20;       +Guid ClubId

&#x20;       +string Title

&#x20;       +DateTime StartTime

&#x20;       +string Location

&#x20;       +int Capacity

&#x20;       +Create(clubId, title, startTime, location, capacity) Event

&#x20;       +HasAvailableSlot(registeredCount) bool

&#x20;   }



&#x20;   class Registration {

&#x20;       +Guid Id

&#x20;       +Guid EventId

&#x20;       +Guid MemberId

&#x20;       +RegistrationStatus Status

&#x20;       +DateTime RegisteredAt

&#x20;       +Create(eventId, memberId) Registration

&#x20;       +Confirm() void

&#x20;       +Cancel() void

&#x20;   }



&#x20;   class CheckIn {

&#x20;       +Guid Id

&#x20;       +Guid RegistrationId

&#x20;       +DateTime CheckedInAt

&#x20;       +string? Note

&#x20;       +Create(registrationId, note) CheckIn

&#x20;   }



&#x20;   Club "1" --> "0..\*" Member : có thành viên (ClubId)

&#x20;   Club "1" --> "0..\*" Event : tổ chức (ClubId)

&#x20;   Event "1" --> "0..\*" Registration : có đơn đăng ký (EventId)

&#x20;   Member "1" --> "0..\*" Registration : thực hiện (MemberId)

&#x20;   Registration "1" --> "0..1" CheckIn : được điểm danh (RegistrationId)

