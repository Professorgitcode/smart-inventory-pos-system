using backend.Application.Common.Abstractions;

namespace backend.Infrastructure.Time;

public class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}