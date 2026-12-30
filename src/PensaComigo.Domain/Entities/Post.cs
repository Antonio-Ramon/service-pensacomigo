using PensaComigo.Domain.Enums;
using PensaComigo.Domain.ValueObjects;

namespace PensaComigo.Domain.Entities;

public class Post
{
    public Guid Id { get; set; }
    public string Titulo { get; set; } = null!;
    public string Slug { get; set; } = null!;

    public string? Dek { get; set; }

    public List<Mood> Moods { get; set; } = [];

    public Guid? EtapaId { get; set; }
    public Etapa? Etapa { get; set; }

    public List<Bloco> Conteudo { get; set; } = [];

    public string ImagemCapa { get; set; } = null!;
    public int TempoLeitura { get; set; }
    public int QtdCurtidas { get; set; }
    public int QtdVisualizacoes { get; set; }

    public Guid AutorId { get; set; }
    public Usuario Autor { get; set; } = null!;

    public StatusPost Status { get; set; }

    public DateTime? DataPublicacao { get; set; }

    public DateTime? DataPrimeiraPublicacao { get; private set; }

    public void RegistrarPrimeiraPublicacao(DateTime? data) => DataPrimeiraPublicacao ??= data;

    public DateTime DataCriacao { get; set; }
    public DateTime DataAtualizacao { get; set; }

    public ICollection<Tag> Tags { get; set; } = [];
    public ICollection<Comentario> Comentarios { get; set; } = [];
    public ICollection<Like> Likes { get; set; } = [];
}