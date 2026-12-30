using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Tags.Criar;

public record CriarTagCommand(string Nome) : ICommand<TagResponse>;
