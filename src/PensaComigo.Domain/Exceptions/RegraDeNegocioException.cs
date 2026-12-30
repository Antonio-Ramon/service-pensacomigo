namespace PensaComigo.Domain.Exceptions;

public sealed class RegraDeNegocioException(string mensagem) : Exception(mensagem);
