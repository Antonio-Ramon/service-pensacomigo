namespace PensaComigo.Domain.Exceptions;

public sealed class NaoEncontradoException(string recurso, object chave)
    : Exception($"{recurso} '{chave}' não encontrado.");
