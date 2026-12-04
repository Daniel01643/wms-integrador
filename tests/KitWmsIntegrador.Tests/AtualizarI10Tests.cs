using System.Text;
using KitWmsIntegrador.Core.ClienteWms;
using KitWmsIntegrador.Core.Configuracao;
using KitWmsIntegrador.Core.Construtores;
using KitWmsIntegrador.Core.Construtores.Dtos;
using KitWmsIntegrador.Core.Leitura;
using KitWmsIntegrador.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace KitWmsIntegrador.Tests;

public sealed class AtualizarI10Tests : IDisposable
{
    private const string Cabecalho = "Documento;Tipo;Nome;IndIEDest;IeXml;IeCorreta;PrecisaUpdate;Logradouro;Numero;Complemento;Bairro;Cidade;UF;CEP;Fone;Email;UltimaNota;Chave;DataXml;Notas;Fonte";

    private readonly string _raiz = Path.Combine(Path.GetTempPath(), "atualizar-i10-" + Guid.NewGuid().ToString("N"));

    public AtualizarI10Tests()
    {
        Directory.CreateDirectory(Path.Combine(_raiz, "Processados", "pacote_1", "sub"));
        Directory.CreateDirectory(Path.Combine(_raiz, "Erro"));
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_raiz, true);
        }
        catch (IOException)
        {
        }
    }

    private static string Chave(int n) => "3526" + n.ToString("D40");

    private static string Xml(string cnpj, string nome, string ie, string ind) => $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <nfeProc xmlns="http://www.portalfiscal.inf.br/nfe" versao="4.00"><NFe><infNFe Id="NFe0" versao="4.00">
          <ide><nNF>1</nNF><serie>6</serie><mod>55</mod><dhEmi>2026-11-10T08:00:00-03:00</dhEmi></ide>
          <emit><CNPJ>01838723009850</CNPJ><xNome>EMIT</xNome></emit>
          <dest><CNPJ>{cnpj}</CNPJ><xNome>{nome}</xNome><enderDest><xLgr>RUA A</xLgr><nro>10</nro><xBairro>CENTRO</xBairro><cMun>3550308</cMun><xMun>SAO PAULO</xMun><UF>SP</UF><CEP>01001000</CEP></enderDest><indIEDest>{ind}</indIEDest><IE>{ie}</IE></dest>
          <det nItem="1"><prod><cProd>A</cProd><xProd>P</xProd><qCom>1.0000</qCom><uCom>UN</uCom><vProd>10.00</vProd><CFOP>5102</CFOP></prod></det>
          <total><ICMSTot><vNF>10.00</vNF></ICMSTot></total>
        </infNFe></NFe></nfeProc>
        """;

    private void GravarXml(int n, string pasta, string cnpj, string nome, string ie, string ind = "1") =>
        File.WriteAllText(Path.Combine(_raiz, pasta, $"nfe{Chave(n)}.xml"), Xml(cnpj, nome, ie, ind));

    private string Csv(params string[] linhas)
    {
        var caminho = Path.Combine(_raiz, "retrato.csv");
        File.WriteAllText(caminho, string.Join("\r\n", new[] { Cabecalho }.Concat(linhas)) + "\r\n", new UTF8Encoding(true));
        return caminho;
    }

    private static string Linha(string doc, string nome, string precisa, int chave) =>
        $"{doc};PJ;{nome};1;123;123;{precisa};;;;;;;;;;1;{Chave(chave)};2026-12-01;1;XML";

    private IConfiguration Config() => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Pastas:Entrada"] = _raiz,
        ["Pastas:Processados"] = "Processados",
        ["Pastas:Erro"] = "Erro",
        ["Operacional:CnpjArmazem"] = "14.605.065/0001-75",
        ["Operacional:CnpjDepositante"] = "01.838.723/0098-50",
        ["Operacional:Deposito"] = "JD",
    }).Build();

    private async Task<(int Codigo, string Saida, FakeCliente Cliente, string Resultado)> Rodar(string csv, FakeCliente? cliente = null, params string[] extra)
    {
        cliente ??= new FakeCliente();
        var resultado = Path.Combine(_raiz, "resultado-" + Guid.NewGuid().ToString("N") + ".csv");
        var args = new[] { AtualizarI10.Argumento, "--csv", csv, "--intervalo-ms", "0", "--saida", resultado }.Concat(extra).ToArray();
        var saida = new StringWriter();
        var codigo = await AtualizarI10.ExecutarAsync(args, saida, Config(), cliente);
        return (codigo, saida.ToString(), cliente, resultado);
    }

    [Fact]
    public void LerCsv_TrataBomAspasEPontoEVirgula()
    {
        var caminho = Path.Combine(_raiz, "q.csv");
        File.WriteAllText(caminho, "Documento;Nome;PrecisaUpdate\r\n11;\"ACME; \"\"X\"\" LTDA\";SIM\r\n22;B;NAO\r\n", new UTF8Encoding(true));

        var linhas = AtualizarI10.LerCsv(caminho);

        Assert.Equal(2, linhas.Count);
        Assert.Equal("Documento", linhas[0].Keys.First());
        Assert.Equal("ACME; \"X\" LTDA", linhas[0]["Nome"]);
        Assert.Equal("NAO", linhas[1]["PrecisaUpdate"]);
    }

    [Fact]
    public async Task Envia_TpacaoU_ComIeDoXml_PulaNaoEDuplicado()
    {
        GravarXml(1, Path.Combine("Processados", "pacote_1", "sub"), "11111111000111", "EMPRESA UM", "123.456.789 110");
        GravarXml(2, "Erro", "22222222000122", "EMPRESA DOIS", "ISENTO", "2");
        var csv = Csv(
            Linha("11.111.111/0001-11", "EMPRESA UM", "SIM", 1),
            Linha("11.111.111/0001-11", "EMPRESA UM", "SIM", 1),
            Linha("33.333.333/0001-33", "NAO ATUALIZA", "NAO", 9),
            Linha("22.222.222/0001-22", "EMPRESA DOIS", "SIM", 2));

        var r = await Rodar(csv);

        Assert.Equal(0, r.Codigo);
        Assert.Equal(2, r.Cliente.Payloads.Count);
        var primeira = Assert.Single(r.Cliente.Payloads[0].Empresa);
        Assert.Equal("U", primeira.Tpacao);
        Assert.Equal("123456789110", primeira.Ie);
        Assert.Equal("ISENTO", r.Cliente.Payloads[1].Empresa[0].Ie);
        Assert.All(r.Cliente.Identificadores, i => Assert.Equal(InterfaceWms.I10, i));
        var res = File.ReadAllText(r.Resultado);
        Assert.StartsWith("\uFEFFDocumento;Nome;IeEnviada;Status;Transacao;Mensagem;DataHora", res);
        Assert.Contains("11.111.111/0001-11;EMPRESA UM;123456789110;OK;T1;Registrado com sucesso", res);
        Assert.Contains("PULADO", res);
        Assert.DoesNotContain("NAO ATUALIZA", res);
        Assert.Contains("OK=2 ERRO=0 SEM_XML=0", r.Saida);
    }

    [Fact]
    public async Task Simular_NaoChamaWms()
    {
        GravarXml(1, "Erro", "11111111000111", "EMPRESA UM", "999");
        var r = await Rodar(Csv(Linha("11.111.111/0001-11", "EMPRESA UM", "SIM", 1)), null, "--simular");

        Assert.Equal(0, r.Codigo);
        Assert.Empty(r.Cliente.Payloads);
        Assert.Contains("ie=999", r.Saida);
        Assert.Contains(";SIMULADO;", File.ReadAllText(r.Resultado));
    }

    [Fact]
    public async Task Limite_ProcessaSoAsPrimeiras()
    {
        GravarXml(1, "Erro", "11111111000111", "UM", "1");
        GravarXml(2, "Erro", "22222222000122", "DOIS", "2");
        var r = await Rodar(Csv(Linha("1", "UM", "SIM", 1), Linha("2", "DOIS", "SIM", 2)), null, "--limite", "1");

        Assert.Single(r.Cliente.Payloads);
    }

    [Fact]
    public async Task ChaveNaoEncontrada_SemXml_EExitCodeZero()
    {
        var r = await Rodar(Csv(Linha("1", "UM", "SIM", 1)));

        Assert.Equal(0, r.Codigo);
        Assert.Empty(r.Cliente.Payloads);
        Assert.Contains(";SEM_XML;", File.ReadAllText(r.Resultado));
        Assert.Contains("SEM_XML=1", r.Saida);
    }

    [Fact]
    public async Task RespostaDeErro_GravaErroEExitCodeUm()
    {
        GravarXml(1, "Erro", "11111111000111", "UM", "1");
        var cliente = new FakeCliente { Resposta = _ => new RespostaWms { Transacao = "T9", Sucesso = "N", Retornos = new[] { new RetornoWms { Sucesso = "N", Mensagem = "Falha qualquer" } } } };

        var r = await Rodar(Csv(Linha("1", "UM", "SIM", 1)), cliente);

        Assert.Equal(1, r.Codigo);
        Assert.Contains("1;UM;1;ERRO;T9;Falha qualquer;", File.ReadAllText(r.Resultado));
    }

    [Fact]
    public async Task AutenticacaoIndisponivel_ParaAExecucao()
    {
        GravarXml(1, "Erro", "11111111000111", "UM", "1");
        GravarXml(2, "Erro", "22222222000122", "DOIS", "2");
        var cliente = new FakeCliente { Resposta = _ => throw new AutenticacaoWmsIndisponivelException("indisponivel", 401, false, DateTimeOffset.UtcNow.AddMinutes(1)) };

        var r = await Rodar(Csv(Linha("1", "UM", "SIM", 1), Linha("2", "DOIS", "SIM", 2)), cliente);

        Assert.Equal(1, r.Codigo);
        Assert.Equal(1, cliente.Chamadas);
        Assert.Contains("Autentica" + "\u00e7\u00e3o do WMS indispon" + "\u00edvel", r.Saida);
        Assert.DoesNotContain(";ERRO;", File.ReadAllText(r.Resultado));
    }

    [Fact]
    public async Task PularOk_IgnoraDocumentosJaOk()
    {
        GravarXml(1, "Erro", "11111111000111", "UM", "1");
        GravarXml(2, "Erro", "22222222000122", "DOIS", "2");
        var csv = Csv(Linha("11.111.111/0001-11", "UM", "SIM", 1), Linha("22.222.222/0001-22", "DOIS", "SIM", 2));
        var anterior = Path.Combine(_raiz, "anterior.csv");
        File.WriteAllText(anterior, "Documento;Nome;IeEnviada;Status;Transacao;Mensagem;DataHora\r\n11111111000111;UM;1;OK;T;ok;x\r\n22222222000122;DOIS;2;ERRO;T;x;x\r\n", new UTF8Encoding(true));

        var r = await Rodar(csv, null, "--pular-ok", anterior);

        Assert.Single(r.Cliente.Payloads);
        Assert.Equal("22.222.222/0001-22", r.Cliente.Payloads[0].Empresa[0].Cnpj);
    }

    [Fact]
    public void ConstrutorI10_PadraoContinuaI_E_SobrecargaAceitaU()
    {
        var nota = new LeitorNotaFiscalXml().Parse(new MemoryStream(Encoding.UTF8.GetBytes(Xml("11111111000111", "X", "55", "1"))), "x.xml");
        var c = new ConstrutorI10(Options.Create(new OpcoesOperacionais()));

        Assert.Equal("I", c.Construir(nota).Empresa[0].Tpacao);
        Assert.Equal("U", c.Construir(nota, "U").Empresa[0].Tpacao);
    }

    private sealed class FakeCliente : IClienteWms
    {
        public List<PayloadI10> Payloads { get; } = new();

        public List<InterfaceWms> Identificadores { get; } = new();

        public int Chamadas { get; private set; }

        public Func<object, RespostaWms> Resposta { get; set; } = _ => new RespostaWms
        {
            Transacao = "T1",
            Sucesso = "S",
            Retornos = new[] { new RetornoWms { Sucesso = "S", Mensagem = "Registrado com sucesso" } },
        };

        public Task<RespostaWms> EnviarAsync(InterfaceWms identificador, object payload, CancellationToken cancellationToken = default)
        {
            Chamadas++;
            var resposta = Resposta(payload);
            Identificadores.Add(identificador);
            Payloads.Add((PayloadI10)payload);
            return Task.FromResult(resposta);
        }

        public Task<RespostaWms> EnviarAsync(InterfaceWms identificador, string jsonBruto, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public ResultadoWms Classificar(RetornoWms retorno) => throw new NotSupportedException();
    }
}
