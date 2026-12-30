namespace PensaComigo.Domain.Common;

public record Pagina<T>(IReadOnlyList<T> Items, int TotalItems);
