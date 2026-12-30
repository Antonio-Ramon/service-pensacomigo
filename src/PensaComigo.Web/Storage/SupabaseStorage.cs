using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using PensaComigo.Application.Storage;
using PensaComigo.Domain.Exceptions;

namespace PensaComigo.Web.Storage;

public class SupabaseStorage(HttpClient http, IOptions<SupabaseOptions> options) : IStorage
{
    private readonly SupabaseOptions _cfg = options.Value;

    public async Task<string> EnviarAsync(string path, Stream conteudo, string contentType, CancellationToken ct)
    {
        using var corpo = new StreamContent(conteudo);
        corpo.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        var resposta = await http.PostAsync($"object/{_cfg.Bucket}/{path}", corpo, ct);

        if (!resposta.IsSuccessStatusCode)
            throw new RegraDeNegocioException("Não foi possível enviar a imagem.");

        return new Uri(http.BaseAddress!, $"object/public/{_cfg.Bucket}/{path}").ToString();
    }
}
