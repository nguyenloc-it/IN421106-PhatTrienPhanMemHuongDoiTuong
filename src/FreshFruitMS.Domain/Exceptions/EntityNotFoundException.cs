namespace FreshFruitMS.Domain.Exceptions;

public sealed class EntityNotFoundException : DomainException
{
    public EntityNotFoundException(string entityName, object id)
        : base($"{entityName} with identifier '{id}' was not found.")
    {
    }
}
