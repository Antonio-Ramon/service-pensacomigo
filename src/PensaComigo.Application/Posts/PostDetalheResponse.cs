using PensaComigo.Application.Etapas;
using PensaComigo.Application.Tags;
using PensaComigo.Domain.Enums;
using PensaComigo.Domain.ValueObjects;

namespace PensaComigo.Application.Posts;

public record PostDetalheResponse(
    Guid Id,
    string Titulo,
    string? Dek,
    string Slug,
    string ImagemCapa,
    IReadOnlyList<Bloco> Conteudo,
    int TempoLeitura,
    int QtdCurtidas,
    int QtdVisualizacoes,
    DateTime DataCriacao,
    DateTime DataAtualizacao,
    AutorResponse Autor,
    IReadOnlyList<TagResponse> Tags,
    StatusPost Status,
    DateTime? DataPublicacao,
    IReadOnlyList<Mood> Moods,
    EtapaResponse? Etapa);

public record AutorResponse(Guid Id, string Nome, string ImagemUrl, string? Bio = null);
