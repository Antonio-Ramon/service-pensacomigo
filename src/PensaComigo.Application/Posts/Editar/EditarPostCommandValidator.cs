namespace PensaComigo.Application.Posts.Editar;

public class EditarPostCommandValidator(TimeProvider relogio) : PostEscritaValidator<EditarPostCommand>(relogio);
