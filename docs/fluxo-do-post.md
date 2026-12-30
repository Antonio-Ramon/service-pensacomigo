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
    AgendadoVencido --> Rascunho: SalvarRascunho
    AgendadoVencido --> Agendado: Agendar
    AgendadoVencido --> Publicado: Publicar / PostPublicado
    AgendadoVencido --> [*]: Deletar / PostRemovido
    Publicado --> Rascunho: SalvarRascunho / PostRemovido
    Publicado --> Agendado: Agendar / PostRemovido
    Publicado --> Publicado: Publicar
    Publicado --> [*]: Deletar / PostRemovido
```

## O que o diagrama não mostra

- **Estado calculado.** O banco guarda `Status` (três valores) e `DataPublicacao`. `AgendadoVencido` é `Agendado` com data que já chegou, decidido na leitura. Nenhum job roda `VencerData`.
- **A data.** Publicar carimba agora se a data está vazia ou é futura; senão mantém a que existe. Agendar grava a escolhida. Rascunho mantém a que tinha. Regra em `FluxoDoPost.DataAposSalvar`.
- **As guardas.** Só o autor edita e deleta (404 para os outros). Agendar exige data futura (`PostEscritaValidator`).

## Transições estranhas, mantidas como estão

A tabela descreve o que o código já fazia. Decisão do dono:

1. **Agendado que vence não anuncia.** O post entra no ar e o feed aberto não fica sabendo.
2. **`AgendadoVencido` para `Rascunho` ou `Agendado` não anuncia `PostRemovido`.** O post sai do ar e quem está lendo não é avisado. De `Publicado`, avisa.
3. **`AgendadoVencido` para `Publicado` anuncia `PostPublicado`** de um post que já estava no ar.
4. **Editar um `AgendadoVencido` mantendo o status exige data futura**, o que tira o post do ar. Para corrigir uma vírgula, só publicando (item 3).
5. **Deletar `Rascunho` ou `Agendado` anuncia `PostRemovido`** com o slug a todos os conectados, de um post que não está no ar (pode já ter estado, se voltou a `Rascunho` ou `Agendado`).
6. **`Publicado` para `Agendado` troca a data da primeira publicação**, que o resto do código trata como congelada.
7. **Rascunho guarda a data de um agendamento desistido.** Publicado depois dessa data, o post estreia no feed com a data antiga, fora do topo.

Fora da tabela, no mesmo assunto: curtir e comentar só conferem se o post existe, não se está no ar.

## Moderação de comentário: avaliada, sem tabela

São dois estados (`Aprovado` verdadeiro ou falso), nasce aprovado, ocultar e reexibir levam sempre ao valor pedido, sem data, guarda ou anúncio. A tabela só repetiria `comentario.Aprovado = cmd.Aprovado`. Vale rever se surgir fila de aprovação, motivo ou aviso em tempo real. Hoje ocultar e deletar comentário não avisam quem está lendo.
