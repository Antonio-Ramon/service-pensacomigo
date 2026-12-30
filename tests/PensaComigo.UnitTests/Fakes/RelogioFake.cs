namespace PensaComigo.UnitTests.Fakes;

public sealed class RelogioFake : TimeProvider
{
    public DateTime Agora { get; set; } = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public override DateTimeOffset GetUtcNow() => new(Agora);
}
