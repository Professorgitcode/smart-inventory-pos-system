namespace backend.Application.Common.Abstractions;

public interface IClock
{
    DateTime Now { get; }
}