using PensaComigo.Application.Etapas;
using PensaComigo.Application.Tags;
using PensaComigo.Domain.Enums;

namespace PensaComigo.Application.Posts;

public record PostResumoResponse(
    Guid Id,
    string Titulo,
    string? Dek,
    string Slug,
    string ImagemCapa,
    int TempoLeitura,
    int QtdCurtidas,
    int QtdVisualizacoes,
    DateTime DataCriacao,
    AutorResponse Autor,
    IReadOnlyList<TagResponse> Tags,
    StatusPost Status,
    DateTime? DataPublicacao,
    IReadOnlyList<Mood> Moods,
    EtapaResponse? Etapa);
