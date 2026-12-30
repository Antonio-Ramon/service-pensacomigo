namespace PensaComigo.Application.Storage;

public interface IStorage
{
    Task<string> EnviarAsync(string path, Stream conteudo, string contentType, CancellationToken ct);
}
