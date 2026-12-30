using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Etapas.Listar;

public record ListarEtapasQuery : IQuery<IReadOnlyList<EtapaResponse>>;
