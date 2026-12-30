namespace PensaComigo.Domain.Entities;

public class Tag
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public DateTime DataCriacao { get; set; }

    public ICollection<Post> Posts { get; set; } = [];
}