# Fluxo do post

Gerado de `FluxoDoPost.Transicoes` (`src/PensaComigo.Domain/Fluxos/FluxoDoPost.cs`), a mesma tabela que os handlers executam. Não edite o diagrama: mude a tabela e rode

```bash
ATUALIZAR_DIAGRAMA=1 dotnet test tests/PensaComigo.UnitTests --filter DiagramaDoPost
```

No PowerShell, defina `$env:ATUALIZAR_DIAGRAMA = '1'` antes do `dotnet test` e apague depois.

Rótulo: `Evento / anúncio no tempo real`. Sem barra, ninguém é avisado.

```mermaid
stateDiagram-v2
    state "No ar" as NoAr {
        AgendadoVencido
        Publicado
    }
    [*] --> Rascunho: SalvarRascunho
    [*] --> Agendado: Agendar
    [*] --> Publicado: Publicar / PostPublicado
    Rascunho --> Rascunho: SalvarRascunho
    Rascunho --> Agendado: Agendar
    Rascunho --> Publicado: Publicar / PostPublicado
    Rascunho --> [*]: Deletar / PostRemovido
    Agendado --> Rascunho: SalvarRascunho
    Agendado --> Agendado: Agendar
    Agendado --> Publicado: Publicar / PostPublicado
    Agendado --> [*]: Deletar / PostRemovido
    Agendado --> AgendadoVencido: VencerData
    AgendadoVencido --> Rascunho: SalvarRascunho / PostRemovido
    AgendadoVencido --> Agendado: Agendar / PostRemovido
    AgendadoVencido --> AgendadoVencido: ManterAgendamento
    AgendadoVencido --> Publicado: Publicar
    AgendadoVencido --> [*]: Deletar / PostRemovido
    Publicado --> Rascunho: SalvarRascunho / PostRemovido
    Publicado --> Agendado: Agendar / PostRemovido
    Publicado --> Publicado: Publicar
    Publicado --> [*]: Deletar / PostRemovido
```

## O que o diagrama não mostra

- **Estado calculado.** O banco guarda `Status` (três valores) e `DataPublicacao`. `AgendadoVencido` é `Agendado` com data que já chegou, decidido na leitura. Nenhum job roda `VencerData`.
- **A data.** A primeira publicação é gravada em `data_primeira_publicacao` quando o post já publicado é salvo de novo. Publicar usa essa data ou carimba agora. Agendar grava a data escolhida em `DataPublicacao`; quando ela vence, a API exibe e ordena pela primeira, se existir. Rascunho fica só com a primeira: agendamento desistido não deixa data. Regra em `FluxoDoPost.DataAposSalvar`.
- **As guardas.** Só o autor edita e deleta (404 para os outros). Agendar exige data futura (`CriarPostCommandValidator` e `EditarPostCommandHandler`); um `AgendadoVencido` salvo com a mesma data, ou sem data, é `ManterAgendamento` e segue no ar.

## Transições estranhas, mantidas como estão

A tabela descreve o que o código já fazia. Decisão do dono:

1. **Agendado que vence não anuncia.** O post entra no ar e o feed aberto não fica sabendo.
2. **Deletar `Rascunho` ou `Agendado` anuncia `PostRemovido`** com o slug a todos os conectados, de um post que não está no ar (pode já ter estado, se voltou a `Rascunho` ou `Agendado`).

Fora da tabela, no mesmo assunto: curtir e comentar só conferem se o post existe, não se está no ar.

## Moderação de comentário: avaliada, sem tabela

São dois estados (`Aprovado` verdadeiro ou falso), nasce aprovado, ocultar e reexibir levam sempre ao valor pedido, sem data, guarda ou anúncio. A tabela só repetiria `comentario.Aprovado = cmd.Aprovado`. Vale rever se surgir fila de aprovação, motivo ou aviso em tempo real. Hoje ocultar e deletar comentário não avisam quem está lendo.
