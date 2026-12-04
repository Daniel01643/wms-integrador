using System.Globalization;
using System.Text;
using KitWmsIntegrador.Core.ClienteWms;
using KitWmsIntegrador.Core.Configuracao;
using KitWmsIntegrador.Core.Construtores;
using KitWmsIntegrador.Core.Construtores.Dtos;
using KitWmsIntegrador.Core.Leitura;
using KitWmsIntegrador.Core.Tempo;
using KitWmsIntegrador.Worker.Configuracao;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KitWmsIntegrador.Worker;

/// <summary>
/// CLI <c>--atualizar-i10 --csv &lt;arquivo&gt; [--simular] [--limite N] [--intervalo-ms 300] [--saida &lt;resultado.csv&gt;]
/// [--pular-ok &lt;resultado.csv&gt;]</c>: reenvia a I10 (empresa) com <c>tpacao=U</c> e a IE correta do XML para as
/// empresas cadastradas antes da correção (até 04/12 a IE ia sempre ISENTO). Lê o retrato (CSV com ';', UTF-8, cabeçalho),
/// usa só as linhas com <c>PrecisaUpdate=SIM</c> (uma por Documento), localiza <c>NFE&lt;Chave&gt;.XML</c> em Processados/Erro
/// (recursivo), monta o payload com o <see cref="ConstrutorI10"/> do serviço e envia pelo mesmo cliente WMS (token por envio e
/// guarda de autenticação). Com <c>--simular</c> não chama o WMS. Nunca imprime token, usuário nem senha.
/// Saída: 0 sem ERRO; 1 com ERRO ou autenticação indisponível (linhas não processadas ficam pendentes); 2 uso inválido.
/// </summary>
public static class AtualizarI10
{
    /// <summary>Argumento que aciona a CLI.</summary>
    public const string Argumento = "--atualizar-i10";

    private const string AcaoAtualizacao = "U";
    private const int MaxMensagem = 300;

    /// <summary>Executa a CLI com a configuração do serviço (<see cref="ConfiguracaoAplicacao"/>).</summary>
    public static Task<int> ExecutarAsync(string[] args) => ExecutarAsync(args, Console.Out, null, null);

    /// <summary>Versão testável: saída, configuração e cliente WMS injetáveis.</summary>
    public static async Task<int> ExecutarAsync(string[] args, TextWriter saida, IConfiguration? configuracao, IClienteWms? clienteInjetado)
    {
        var csv = ValorDe(args, "--csv");
        if (string.IsNullOrWhiteSpace(csv) || !File.Exists(csv))
        {
            saida.WriteLine("Uso: --atualizar-i10 --csv <arquivo> [--simular] [--limite N] [--intervalo-ms 300] [--saida <resultado.csv>] [--pular-ok <resultado.csv>]");
            saida.WriteLine("Arquivo --csv não informado ou inexistente.");
            return 2;
        }

        var simular = args.Contains("--simular");
        int? limite = null;
        if (ValorDe(args, "--limite") is { } l)
        {
            if (!int.TryParse(l, NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n < 1)
            {
                saida.WriteLine("--limite deve ser um inteiro maior que zero.");
                return 2;
            }

            limite = n;
        }

        var intervalo = 300;
        if (ValorDe(args, "--intervalo-ms") is { } iv
            && (!int.TryParse(iv, NumberStyles.None, CultureInfo.InvariantCulture, out intervalo) || intervalo > 600_000))
        {
            saida.WriteLine("--intervalo-ms deve ser um inteiro entre 0 e 600000.");
            return 2;
        }

        var pularOk = ValorDe(args, "--pular-ok");
        if (pularOk is not null && !File.Exists(pularOk))
        {
            saida.WriteLine("Arquivo de --pular-ok inexistente.");
            return 2;
        }

        var arquivoSaida = ValorDe(args, "--saida")
            ?? Path.Combine(
                Path.GetDirectoryName(Path.GetFullPath(csv))!,
                $"{Path.GetFileNameWithoutExtension(csv)}-resultado-{DateTime.Now:yyyyMMdd-HHmmss}.csv");

        var config = configuracao ?? ConfiguracaoAplicacao.Criar(args);
        var operacional = new OpcoesOperacionais();
        config.GetSection(OpcoesOperacionais.Secao).Bind(operacional);
        var pastas = new OpcoesPasta();
        config.GetSection(OpcoesPasta.Secao).Bind(pastas);
        if (string.IsNullOrWhiteSpace(pastas.Entrada))
        {
            pastas.Entrada = config.GetSection(OpcoesEntrada.Secao)["PastaEntrada"] ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(pastas.Entrada))
        {
            saida.WriteLine("Pastas:Entrada não configurada.");
            return 2;
        }

        ServiceProvider? provider = null;
        var cliente = clienteInjetado;
        if (!simular && cliente is null)
        {
            var wms = new OpcoesWms();
            config.GetSection(OpcoesWms.Secao).Bind(wms);
            if (string.IsNullOrWhiteSpace(wms.Usuario) || string.IsNullOrWhiteSpace(wms.Senha))
            {
                saida.WriteLine("Credenciais ausentes. Defina WMS__Usuario e WMS__Senha no ambiente.");
                return 2;
            }

            provider = CriarProvedor(config);
            cliente = provider.GetRequiredService<IClienteWms>();
        }

        try
        {
            var linhas = LerCsv(csv);
            var jaOk = pularOk is null ? new HashSet<string>() : LerDocumentosOk(pularOk);
            return await ProcessarAsync(
                linhas, simular, limite, intervalo, jaOk, pastas, operacional, cliente, saida, arquivoSaida).ConfigureAwait(false);
        }
        finally
        {
            provider?.Dispose();
        }
    }

    private static async Task<int> ProcessarAsync(
        List<Dictionary<string, string>> linhas, bool simular, int? limite, int intervalo, HashSet<string> jaOk,
        OpcoesPasta pastas, OpcoesOperacionais operacional, IClienteWms? cliente, TextWriter saida, string arquivoSaida)
    {
        var construtor = new ConstrutorI10(Options.Create(operacional));
        var leitor = new LeitorNotaFiscalXml();
        Dictionary<string, string>? indice = null;

        var vistos = new HashSet<string>();
        int ok = 0, erro = 0, semXml = 0, simulado = 0, pulado = 0, processadas = 0;
        var parouPorAutenticacao = false;
        var enviou = false;

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(arquivoSaida))!);
        using (var escritor = new StreamWriter(arquivoSaida, false, new UTF8Encoding(true)) { AutoFlush = true })
        {
            escritor.WriteLine("Documento;Nome;IeEnviada;Status;Transacao;Mensagem;DataHora");

            void Registrar(string documento, string nome, string ie, string status, string transacao, string mensagem)
            {
                escritor.WriteLine(string.Join(';', new[]
                {
                    Campo(documento), Campo(nome), Campo(ie), status, Campo(transacao),
                    Campo(Truncar(mensagem)), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                }));
                saida.WriteLine($"{documento} | {nome} | ie={ie} | {status}" + (string.IsNullOrEmpty(mensagem) ? string.Empty : " | " + Truncar(mensagem)));
            }

            foreach (var linha in linhas)
            {
                if (!string.Equals(Valor(linha, "PrecisaUpdate").Trim(), "SIM", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var documento = Valor(linha, "Documento").Trim();
                var nome = Valor(linha, "Nome").Trim();
                var chaveDoc = ChaveDocumento(documento);
                if (!vistos.Add(chaveDoc))
                {
                    pulado++;
                    Registrar(documento, nome, string.Empty, "PULADO", string.Empty, "Documento duplicado no CSV.");
                    continue;
                }

                if (jaOk.Contains(chaveDoc))
                {
                    pulado++;
                    Registrar(documento, nome, string.Empty, "PULADO", string.Empty, "Já OK em execução anterior (--pular-ok).");
                    continue;
                }

                if (limite is { } max && processadas >= max)
                {
                    break;
                }

                processadas++;
                indice ??= IndexarXmls(pastas);
                var chave = Valor(linha, "Chave").Trim();
                if (!indice.TryGetValue(chave.ToUpperInvariant(), out var caminho))
                {
                    semXml++;
                    Registrar(documento, nome, string.Empty, "SEM_XML", string.Empty, "XML da chave não encontrado em Processados/Erro.");
                    continue;
                }

                PayloadI10 payload;
                try
                {
                    payload = construtor.Construir(leitor.ParseArquivo(caminho), AcaoAtualizacao);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    erro++;
                    Registrar(documento, nome, string.Empty, "ERRO", string.Empty, "Falha ao ler o XML: " + ex.Message);
                    continue;
                }

                var ie = payload.Empresa[0].Ie;
                if (simular)
                {
                    simulado++;
                    Registrar(documento, nome, ie, "SIMULADO", string.Empty, $"tpacao={payload.Empresa[0].Tpacao}");
                    continue;
                }

                if (enviou && intervalo > 0)
                {
                    await Task.Delay(intervalo).ConfigureAwait(false);
                }

                enviou = true;
                try
                {
                    var resp = await cliente!.EnviarAsync(InterfaceWms.I10, payload).ConfigureAwait(false);
                    var mensagem = resp.Retornos.Select(r => r.Mensagem).FirstOrDefault(m => !string.IsNullOrWhiteSpace(m)) ?? string.Empty;
                    var sucesso = string.Equals(resp.Sucesso, "S", StringComparison.OrdinalIgnoreCase)
                        || resp.Retornos.Any(r => string.Equals(r.Sucesso, "S", StringComparison.OrdinalIgnoreCase)
                            || r.Mensagem.Contains("Registrado com sucesso", StringComparison.OrdinalIgnoreCase));
                    if (sucesso)
                    {
                        ok++;
                    }
                    else
                    {
                        erro++;
                    }

                    Registrar(documento, nome, ie, sucesso ? "OK" : "ERRO", resp.Transacao, mensagem);
                }
                catch (AutenticacaoWmsIndisponivelException)
                {
                    parouPorAutenticacao = true;
                    break;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    erro++;
                    Registrar(documento, nome, ie, "ERRO", string.Empty, ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        if (parouPorAutenticacao)
        {
            saida.WriteLine("Autenticação do WMS indisponível: execução interrompida. As linhas não processadas continuam pendentes; rode de novo com --pular-ok <resultado.csv>.");
        }

        saida.WriteLine(
            $"Resumo: total={ok + erro + semXml + simulado} OK={ok} ERRO={erro} SEM_XML={semXml} SIMULADO={simulado} PULADO={pulado}. Resultado: {arquivoSaida}");
        return erro == 0 && !parouPorAutenticacao ? 0 : 1;
    }

    /// <summary>Índice chave (maiúscula) -> XML mais recente, varrendo Processados e Erro recursivamente (uma única passada).</summary>
    private static Dictionary<string, string> IndexarXmls(OpcoesPasta pastas)
    {
        var indice = new Dictionary<string, (string Caminho, DateTime Data)>(StringComparer.Ordinal);
        var opcoes = new EnumerationOptions { RecurseSubdirectories = true, MatchCasing = MatchCasing.CaseInsensitive, IgnoreInaccessible = true };
        foreach (var raiz in new[] { pastas.CaminhoProcessados, pastas.CaminhoErro })
        {
            if (!Directory.Exists(raiz))
            {
                continue;
            }

            foreach (var arquivo in Directory.EnumerateFiles(raiz, "NFE*.XML", opcoes))
            {
                var nome = Path.GetFileNameWithoutExtension(arquivo);
                if (nome.Length != 47)
                {
                    continue;
                }

                var chave = nome[3..].ToUpperInvariant();
                var data = File.GetLastWriteTimeUtc(arquivo);
                if (!indice.TryGetValue(chave, out var atual) || data > atual.Data)
                {
                    indice[chave] = (arquivo, data);
                }
            }
        }

        return indice.ToDictionary(p => p.Key, p => p.Value.Caminho, StringComparer.Ordinal);
    }

    /// <summary>Lê o CSV (';', aspas duplas, BOM) e devolve uma linha por registro, indexada pelo nome da coluna.</summary>
    public static List<Dictionary<string, string>> LerCsv(string caminho)
    {
        using var leitor = new StreamReader(caminho, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: true);
        var registros = DividirRegistros(leitor.ReadToEnd());
        var resultado = new List<Dictionary<string, string>>();
        if (registros.Count == 0)
        {
            return resultado;
        }

        var cabecalho = registros[0].Select(c => c.Trim()).ToList();
        foreach (var campos in registros.Skip(1))
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < cabecalho.Count; i++)
            {
                d[cabecalho[i]] = i < campos.Count ? campos[i] : string.Empty;
            }

            resultado.Add(d);
        }

        return resultado;
    }

    private static List<List<string>> DividirRegistros(string texto)
    {
        var registros = new List<List<string>>();
        var campos = new List<string>();
        var atual = new StringBuilder();
        var aspas = false;
        for (var i = 0; i < texto.Length; i++)
        {
            var c = texto[i];
            if (aspas)
            {
                if (c == '"' && i + 1 < texto.Length && texto[i + 1] == '"')
                {
                    atual.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    aspas = false;
                }
                else
                {
                    atual.Append(c);
                }

                continue;
            }

            switch (c)
            {
                case '"':
                    aspas = true;
                    break;
                case ';':
                    campos.Add(atual.ToString());
                    atual.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    campos.Add(atual.ToString());
                    atual.Clear();
                    if (campos.Count > 1 || campos[0].Length > 0)
                    {
                        registros.Add(campos);
                    }

                    campos = new List<string>();
                    break;
                default:
                    atual.Append(c);
                    break;
            }
        }

        if (atual.Length > 0 || campos.Count > 0)
        {
            campos.Add(atual.ToString());
            if (campos.Count > 1 || campos[0].Length > 0)
            {
                registros.Add(campos);
            }
        }

        return registros;
    }

    private static HashSet<string> LerDocumentosOk(string caminho) =>
        LerCsv(caminho)
            .Where(l => string.Equals(Valor(l, "Status").Trim(), "OK", StringComparison.OrdinalIgnoreCase))
            .Select(l => ChaveDocumento(Valor(l, "Documento")))
            .ToHashSet();

    /// <summary>Documento comparável: só dígitos quando houver (CNPJ com ou sem máscara); senão o texto em maiúsculas.</summary>
    private static string ChaveDocumento(string documento)
    {
        var digitos = new string(documento.Where(char.IsAsciiDigit).ToArray());
        return digitos.Length > 0 ? digitos : documento.Trim().ToUpperInvariant();
    }

    private static string Valor(Dictionary<string, string> linha, string coluna) =>
        linha.TryGetValue(coluna, out var v) ? v ?? string.Empty : string.Empty;

    private static string Truncar(string texto)
    {
        var t = (texto ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();
        return t.Length <= MaxMensagem ? t : t[..MaxMensagem];
    }

    private static string Campo(string valor)
    {
        valor ??= string.Empty;
        // Aspas quando houver separador, aspas ou quebra de linha.
        return valor.IndexOfAny(new[] { ';', '"', '\r', '\n' }) >= 0 ? "\"" + valor.Replace("\"", "\"\"") + "\"" : valor;
    }

    private static string? ValorDe(string[] args, string nome)
    {
        var i = Array.IndexOf(args, nome);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    /// <summary>Mesmo registro do serviço (cliente único, guarda de autenticação), sem alerta por e-mail.</summary>
    private static ServiceProvider CriarProvedor(IConfiguration config)
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.AddSimpleConsole());
        services.AddSingleton<IClock, SystemClock>();
        services.AddOptions<OpcoesWms>().Bind(config.GetSection(OpcoesWms.Secao));
        services.AddSingleton<IAlertaAutenticacaoWms, AlertaNulo>();
        services.AdicionarClienteWms();
        return services.BuildServiceProvider();
    }

    private sealed class AlertaNulo : IAlertaAutenticacaoWms
    {
        public Task IndisponivelAsync(int? status, DateTimeOffset proximaTentativaUtc, CancellationToken ct) => Task.CompletedTask;

        public Task RecuperadoAsync(CancellationToken ct) => Task.CompletedTask;
    }
}
