namespace PensaComigo.Evidencia;

public static class Programa
{
    public static int Main(string[] args)
    {
        switch (args)
        {
            case ["descricao"]:
                var erros = DescricaoDoPr.Validar(Environment.GetEnvironmentVariable("DESCRICAO_PR"));
                foreach (var erro in erros) Console.Error.WriteLine($"- {erro}");
                Console.WriteLine(erros.Count == 0 ? "Descrição do PR completa." : "Corrija a descrição do PR.");
                return erros.Count == 0 ? 0 : 1;

            case ["relatorio", var pastaTrx, var listaDeArquivos, var fluxoNaBase, var catracaNaBase]:
                Console.Write(Relatorio.Gerar(
                    new MapaDeFuncionalidades(File.ReadAllText("FEATURE_MAP.md")),
                    File.ReadAllLines(listaDeArquivos),
                    [
                        new Check("Formatação", Variavel("RESULTADO_FORMATACAO")),
                        new Check("Catraca de analisadores", Variavel("RESULTADO_CATRACA")),
                        new Check("Testes unitários", Variavel("RESULTADO_UNITARIOS"), true, Trx(pastaTrx, "unitarios")),
                        new Check("Testes de integração", Variavel("RESULTADO_INTEGRACAO"), true, Trx(pastaTrx, "integracao")),
                        new Check("Testes ponta a ponta", Variavel("RESULTADO_E2E"), true, Trx(pastaTrx, "e2e")),
                    ],
                    Variavel("COMMIT"),
                    File.ReadAllText("docs/fluxo-do-post.md"),
                    File.ReadAllText(fluxoNaBase),
                    Afrouxada(catracaNaBase)));
                return 0;

            case ["catraca"]:
                return Catraca.Rodar(regenerar: false, aceitarAumento: false);

            case ["catraca", "--regenerar"]:
                return Catraca.Rodar(regenerar: true, aceitarAumento: false);

            case ["catraca", "--regenerar", "--aceitar-aumento"]:
                return Catraca.Rodar(regenerar: true, aceitarAumento: true);

            default:
                Console.Error.WriteLine("Uso: descricao | catraca [--regenerar [--aceitar-aumento]] | relatorio <pasta dos .trx> <arquivo com a lista de alterados> <diagrama do fluxo na base> <catraca na base>");
                return 2;
        }
    }

    private static List<Mudanca> Afrouxada(string catracaNaBase)
    {
        var antes = Catraca.Ler(File.ReadAllLines(catracaNaBase));
        return antes.Count == 0 ? [] : Catraca.Subiu(antes, Catraca.Ler(File.ReadAllLines(Catraca.Congelado)));
    }

    private static string Variavel(string nome) =>
        Environment.GetEnvironmentVariable(nome) ?? throw new InvalidOperationException($"Falta a variável {nome}.");

    private static string? Trx(string pasta, string nome)
    {
        var caminho = Path.Combine(pasta, nome + ".trx");
        return File.Exists(caminho) ? File.ReadAllText(caminho) : null;
    }
}
