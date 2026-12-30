# Verificação formal da fatia crítica

Testes comuns rodam uma ordem de cada vez, e a corrida só aparece por sorte. Aqui um verificador executa os pedidos simultâneos em **todas** as ordens possíveis entre os passos que tocam o banco. Roda no `dotnet test` de sempre, em segundos:

```bash
dotnet test tests/PensaComigo.UnitTests --filter "FullyQualifiedName~Formal"        # o modelo
dotnet test tests/PensaComigo.IntegrationTests --filter "FullyQualifiedName~Contraexemplos"  # os achados, em Postgres real
```

## O que é modelo e o que é código

| Parte | Origem |
|---|---|
| Handlers de curtir, descurtir, editar e deletar | código de produção |
| `UnitOfWorkBehavior` e a tabela `FluxoDoPost` | código de produção |
| Banco: índice único, `UPDATE` atômico, trava de linha, colunas que o EF grava | **modelo**, nos testes. Os repositórios de `Persistence` não rodam |
| Relógio e validadores | relógio falso; validador não roda. A exigência de data futura ao editar está no handler, então essa roda |

## Resultado

| Regra | Sem a correção (variante mantida no verificador) | Código de hoje |
|---|---|---|
| O contador é o número de curtidas | **Falha** quando o mesmo visitante faz dois pedidos iguais ao mesmo tempo | Contador e `Like` na mesma transação: passa |
| `Publicado` nunca tem data futura | **Falha** com reagendar e publicar ao mesmo tempo | `DataAtualizacao` como token de concorrência: passa, o segundo recebe 409 |
| O feed avisado concorda com o status | **Falha** com duas edições simultâneas | O mesmo token: passa |

Os casos de curtir, descurtir e data futura são repetidos na API com Postgres real. O do feed, não.

A variante sem correção fica nos testes: ela prova que o verificador ainda enxerga o defeito.

## O que isto não prova

- **Que o Postgres é como o modelo.** Só os três casos acima foram conferidos no banco real. A espera pela trava, de que o candidato das curtidas depende, vem da [documentação](https://www.postgresql.org/docs/16/transaction-iso.html) (READ COMMITTED).
- **O feed quando um agendado entra no ar pelo relógio.** Nenhum aviso sai nessa hora, e o modelo não cobra o feed nas rodadas em que isso acontece.
- **Mais pedidos do que os explorados.** Curtidas: 2 pedidos sem transação, 3 com ela, 2 visitantes. Post: 2 pedidos do autor mais o relógio. Mais pedidos **simultâneos** do que isso é extrapolação. Rodadas uma depois da outra só estão cobertas no post com o token: nele, todo começo válido termina num começo válido.
- **A data da primeira publicação.** O modelo não guarda `data_primeira_publicacao`: todo pedido a lê vazia. E o pedido de agendar escolhe uma data que o relógio do modelo nunca alcança.
- **A ordem de entrega dos avisos.** O modelo avisa junto do commit. Na API o aviso sai depois, e dois avisos podem chegar trocados. O token de concorrência não resolve isso.
- **Curtir ou descurtir enquanto o post é deletado**, queda do processo ou da conexão no meio, e os outros campos do post (título, blocos, tags).

O limite de comentários ficou de fora: ler e gravar é um passo só, dentro de um `lock`, e a propriedade em `LimiteDeComentariosPropriedadesTests` já cobre. O furo que resta (uma contagem por instância da API) está anotado no código.

## Como se mantém junto do código

- Mudou a ordem dos passos ou a regra num handler: o modelo executa o handler novo sozinho.
- Mudou um método do `ILikeRepository` ou do `IUnitOfWork`: o modelo não compila até ser atualizado.
- **Mudou o `IPostRepository`:** pode compilar. `Sessao` herda `PostRepositorioFake`, e o fake passa a responder no lugar do modelo. Com um parâmetro a mais em `AjustarCurtidasAsync`, compilou e os testes `Formal` reprovaram. Confira o método correspondente em `Sessao`.
- **Mudou só o banco** (índice, transação aberta no `Program.cs`, isolamento): o modelo não percebe. `ContraexemplosTests` percebe se o resultado dos três casos mudar. Atualize a classe `Banco` do modelo.
- Corrigiu uma corrida no handler ou em outro código que o modelo executa: a lista de achados reprova até encolher. Lista que cresce é corrida nova.
- **Corrigiu uma corrida só no banco** (token de concorrência no mapeamento, por exemplo): a lista continua igual e verde. Quem reprova é `ContraexemplosTests`, e só nos três casos que ele repete. Atualize a classe `Banco` à mão; aí a lista encolhe.

## Por que não uma ferramenta pronta

Consultado em 2026-12-30:

- [TLA+](https://github.com/tlaplus/tlaplus): exige Java 11+ no CI e uma segunda descrição do sistema, em outra linguagem, que ninguém compara com o código. Volta à mesa se o fluxo passar por mais de um serviço.
- [Coyote](https://github.com/microsoft/coyote): controla código C# real, mas reescreve os binários, e a página avisa que não achar erro não prova que a busca foi completa.
- [CsCheck](https://github.com/AnthonyLloyd/CsCheck), que já usamos: a parte paralela sorteia os casos, não percorre todas as ordens.

O verificador próprio é a classe `Agenda`, sem dependência nova, testada contra casos de resposta conhecida.
