namespace UltimateTalent.Domain.Common;

/// <summary>Entité à clé primaire Guid.</summary>
public abstract class Entity
{
    public Guid Id { get; set; } = Guid.NewGuid();
}

/// <summary>Entités dont la date de dernière modification est renseignée automatiquement par le DbContext.</summary>
public interface IHasUpdatedAt
{
    DateTime? UpdatedAtUtc { get; set; }
}

/// <summary>Violation d'une règle métier.</summary>
public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
