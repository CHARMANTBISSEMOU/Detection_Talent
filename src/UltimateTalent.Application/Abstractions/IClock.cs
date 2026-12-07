namespace UltimateTalent.Application.Abstractions;

/// <summary>Source de temps injectable (permet des tests déterministes).</summary>
public interface IClock
{
    DateTime UtcNow { get; }
}
