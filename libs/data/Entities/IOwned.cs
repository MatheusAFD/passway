namespace Passway.Data.Entities;

public interface IOwned
{
    Guid? OwnerId { get; }
}
