using MediatR;
using PensaComigo.Application.Storage;

namespace PensaComigo.Application.Imagens.Enviar;

public class EnviarImagemCommandHandler(IStorage storage)
    : IRequestHandler<EnviarImagemCommand, ImagemResponse>
{
    public async Task<ImagemResponse> Handle(EnviarImagemCommand cmd, CancellationToken ct)
    {
        var extensao = Path.GetExtension(cmd.NomeArquivo).ToLowerInvariant();
        var path = $"posts/{cmd.UsuarioId}/{Guid.NewGuid()}{extensao}";

        var url = await storage.EnviarAsync(path, cmd.Conteudo, ImagensPermitidas.Tipos[extensao], ct);

        return new ImagemResponse(path, url);
    }
}
