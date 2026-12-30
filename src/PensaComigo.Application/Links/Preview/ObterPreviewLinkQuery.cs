using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Links.Preview;

public record ObterPreviewLinkQuery(string Url) : IQuery<LinkPreviewResponse>;
