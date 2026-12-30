namespace PensaComigo.Domain.Entities;

public class Usuario
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = null!;
    public string Email { get; set; } = null!;

    // Subject do token Google (preenchido no primeiro login). Nullable até lá.
    public string? GoogleId { get; set; }

    public string ImagemUrl { get; set; } = null!;

    public string? Bio { get; set; }

    public bool IsAdmin { get; set; } = true;

    public DateTime DataCriacao { get; set; }

    public ICollection<Post> Posts { get; set; } = [];
}