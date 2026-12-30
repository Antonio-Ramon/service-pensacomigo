namespace PensaComigo.Domain.Exceptions;

public class NaoAutorizadoException(string mensagem) : Exception(mensagem);
