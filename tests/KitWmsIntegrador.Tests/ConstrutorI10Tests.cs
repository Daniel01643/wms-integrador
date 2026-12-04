using KitWmsIntegrador.Core.Configuracao;
using KitWmsIntegrador.Core.Construtores;
using KitWmsIntegrador.Core.Leitura;
using KitWmsIntegrador.Core.Modelos;
using Microsoft.Extensions.Options;

namespace KitWmsIntegrador.Tests;

public class ConstrutorI10Tests
{
    private static readonly string PastaRecursos =
        Path.Combine(AppContext.BaseDirectory, "Recursos");

    private const string Xml1 = "NFE35251201838723009850550060156658071604491612.XML";

    private static NotaFiscal LerXml1() =>
        new LeitorNotaFiscalXml().ParseArquivo(Path.Combine(PastaRecursos, Xml1));

    private static OpcoesOperacionais OperacionalPadrao() => new()
    {
        Deposito = "JD",
        CnpjArmazem = "14.605.065/0001-75",
        CnpjDepositante = "01.838.723/0098-50",
    };

    private static ConstrutorI10 Criar(OpcoesOperacionais? op = null) =>
        new(Options.Create(op ?? OperacionalPadrao()));

    [Fact]
    public void Construir_GeraUmaUnicaEmpresa()
    {
        var nota = LerXml1();

        var payload = Criar().Construir(nota);

        Assert.Single(payload.Empresa);
    }

    [Fact]
    public void Construir_CnpjENome_VemDoDestinatario()
    {
        var nota = LerXml1();

        var empresa = Assert.Single(Criar().Construir(nota).Empresa);

        // CNPJ do destinatário sai com máscara (regra confirmada).
        Assert.Equal("28.288.914/0001-19", empresa.Cnpj);
        Assert.Equal(nota.DestinatarioNome, empresa.Razaosocial);
    }

    [Fact]
    public void Construir_Endereco_VemDoDestinatario()
    {
        var nota = LerXml1();

        var empresa = Assert.Single(Criar().Construir(nota).Empresa);

        Assert.Equal(nota.Endereco!.Logradouro ?? string.Empty, empresa.Endereco);
        Assert.Equal(nota.Endereco!.Numero ?? string.Empty, empresa.Numero);
        Assert.Equal(nota.Endereco!.Bairro ?? string.Empty, empresa.Bairro);
        Assert.Equal(nota.Endereco!.Municipio ?? string.Empty, empresa.Cidade);
        Assert.Equal(nota.Endereco!.Uf ?? string.Empty, empresa.Uf);
        // CEP sai com máscara (regra confirmada): 05705901 → 05705-901.
        Assert.Equal("05705-901", empresa.Cep);
    }

    [Fact]
    public void Construir_CnpjsOperacionais_VemDaConfig()
    {
        var nota = LerXml1();

        var empresa = Assert.Single(Criar().Construir(nota).Empresa);

        Assert.Equal("14.605.065/0001-75", empresa.CnpjArmazem);
        Assert.Equal("01.838.723/0098-50", empresa.CnpjProprietaria);
        Assert.Equal("JD", empresa.Deposito);
    }

    [Fact]
    public void Construir_ValoresFixos_SeguemOTemplate()
    {
        var nota = LerXml1();

        var empresa = Assert.Single(Criar().Construir(nota).Empresa);

        // indireto confirmado BRF = "IN" (INDIRETO), não "CL".
        Assert.Equal("IN", empresa.Indireto);
        Assert.Equal("I", empresa.Tpacao);
        Assert.Equal("ISENTO", empresa.Ie); // XML1: indIEDest=9 sem IE
        Assert.Equal("B", empresa.Classe);
    }

    [Fact]
    public void ConstruirJson_GeraNomesExatosDoContrato()
    {
        var nota = LerXml1();

        var json = Criar().ConstruirJson(nota);

        Assert.Contains("\"EMPRESA\"", json);
        Assert.Contains("\"cnpj\":\"28.288.914/0001-19\"", json);
        Assert.Contains("\"cnpjArmazem\":\"14.605.065/0001-75\"", json);
        Assert.Contains("\"deposito\":\"JD\"", json);
    }

    private static NotaFiscal LerSintetica(string destInterno)
    {
        var xml = "<nfeProc xmlns=\"http://www.portalfiscal.inf.br/nfe\"><NFe><infNFe Id=\"NFe35260100000000000000550010000000011000000011\">" +
                  "<ide><nNF>1</nNF></ide><emit><CNPJ>00000000000191</CNPJ><xNome>EMIT</xNome></emit>" +
                  "<dest>" + destInterno + "<xNome>DEST TESTE</xNome></dest></infNFe></NFe></nfeProc>";
        using var s = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(xml));
        return new LeitorNotaFiscalXml().Parse(s, "sintetico.xml");
    }

    private string IeDe(string destInterno) =>
        Assert.Single(Criar().Construir(LerSintetica(destInterno)).Empresa).Ie;

    [Fact]
    public void Ie_ContribuinteComIe_EnviaDigitosDaIe() =>
        Assert.Equal("111222333444", IeDe("<CNPJ>11222333000181</CNPJ><IE>111222333444</IE><indIEDest>1</indIEDest>"));

    [Fact]
    public void Ie_ComFormatacao_Normaliza() =>
        Assert.Equal("111222333444", IeDe("<CNPJ>11222333000181</CNPJ><IE> 111.222.333-444 </IE><indIEDest>1</indIEDest>"));

    [Fact]
    public void Ie_Cpf_SempreIsento() =>
        Assert.Equal("ISENTO", IeDe("<CPF>12345678909</CPF><IE>111222333444</IE><indIEDest>1</indIEDest>"));

    [Fact]
    public void Ie_IndIeDest2_Isento() =>
        Assert.Equal("ISENTO", IeDe("<CNPJ>11222333000181</CNPJ><indIEDest>2</indIEDest>"));

    [Fact]
    public void Ie_IndIeDest9SemIe_Isento() =>
        Assert.Equal("ISENTO", IeDe("<CNPJ>11222333000181</CNPJ><indIEDest>9</indIEDest>"));

    [Fact]
    public void Ie_LiteralIsento_Isento() =>
        Assert.Equal("ISENTO", IeDe("<CNPJ>11222333000181</CNPJ><IE>ISENTO</IE><indIEDest>1</indIEDest>"));

    [Fact]
    public void Ie_SemElementos_Isento() =>
        Assert.Equal("ISENTO", IeDe("<CNPJ>11222333000181</CNPJ>"));
}