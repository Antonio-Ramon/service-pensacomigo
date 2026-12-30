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
| Relógio e validadores | relógio falso; validador não roda |

## Resultado

| Regra | Desenho atual | Candidato a correção |
|---|---|---|
| O contador é o número de curtidas | **Falha** quando o mesmo visitante faz dois pedidos iguais ao mesmo tempo. Descurtir em dobro desconta 2; curtir em dobro soma 2. O segundo pedido recebe 409, mas o contador já mudou | Contador e commit na mesma transação: passa |
| `Publicado` nunca tem data futura | **Falha** com reagendar e publicar ao mesmo tempo | Token de concorrência na linha do post: passa |
| O feed avisado concorda com o status | **Falha** com publicar junto de reagendar ou salvar rascunho: o post sai do ar e o último aviso foi "publicado" | O mesmo token: passa |

Os três primeiros casos (descurtir, curtir e a data futura) foram repetidos passo a passo na API com Postgres real, com o mesmo resultado. O do feed, não.

São achados conhecidos: nada foi corrigido. Escolher a correção é decisão do dono.

## O que isto não prova

- **Que o Postgres é como o modelo.** Só os três casos acima foram conferidos no banco real. A espera pela trava, de que o candidato das curtidas depende, vem da [documentação](https://www.postgresql.org/docs/16/transaction-iso.html) (READ COMMITTED).
- **Que os candidatos funcionam em produção.** Eles não existem no código. O das curtidas foi montado uma vez numa cópia descartável e o contador ficou certo nos dois casos em Postgres real. Com o `Status` como token, na mesma cópia, o segundo pedido do caso da data futura recebeu 409; uma versão da linha inteira, que é o que o modelo aprova, não foi testada no banco.
- **Mais pedidos do que os explorados.** Curtidas: 2 pedidos no desenho atual, 3 no candidato, 2 visitantes. Post: 2 pedidos do autor mais o relógio. Mais pedidos **simultâneos** do que isso é extrapolação. Rodadas uma depois da outra só estão cobertas no post com o candidato: nele, todo começo válido termina num começo válido. No desenho atual isso vale fora dos achados conhecidos: eles terminam com data futura num `Publicado` ou com o feed discordando do status, e o modelo não explora o que vem depois.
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
