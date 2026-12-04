using System.Text.Json;
using KitWmsIntegrador.Core.ClienteWms;
using KitWmsIntegrador.Core.Configuracao;
using KitWmsIntegrador.Core.Construtores.Dtos;
using KitWmsIntegrador.Core.Modelos;
using Microsoft.Extensions.Options;

namespace KitWmsIntegrador.Core.Construtores;

/// <summary>
/// Implementação do <see cref="IConstrutorI10"/>. Monta a EMPRESA a partir do
/// destinatário do XML (CNPJ/nome/endereço). Campos não disponíveis no XML ficam em
/// branco/defaults do template; armazém/proprietária/depósito vêm da config operacional.
/// </summary>
public sealed class ConstrutorI10 : IConstrutorI10
{
    private readonly OpcoesOperacionais _operacional;

    public ConstrutorI10(IOptions<OpcoesOperacionais> operacional)
    {
        _operacional = operacional.Value;
    }

    /// <inheritdoc />
    public PayloadI10 Construir(NotaFiscal nota) => Construir(nota, "I");

    /// <summary>Igual a <see cref="Construir(NotaFiscal)"/>, com <c>tpacao</c> explícito (ex.: <c>U</c> na atualização das empresas).</summary>
    public PayloadI10 Construir(NotaFiscal nota, string tpacao)
    {
        ArgumentNullException.ThrowIfNull(nota);

        var endereco = nota.Endereco;

        var empresa = new EmpresaI10
        {
            Razaosocial = nota.DestinatarioNome,
            Cnpj = FormatoWms.Documento(nota.DestinatarioCnpj), // CHAVE, com máscara
            Endereco = endereco?.Logradouro ?? string.Empty,
            Numero = endereco?.Numero ?? string.Empty,
            Bairro = endereco?.Bairro ?? string.Empty,
            Cidade = endereco?.Municipio ?? string.Empty,
            Uf = endereco?.Uf ?? string.Empty,
            Cep = FormatoWms.Cep(endereco?.Cep),
            Ie = InscricaoEstadual(nota),
            Tpacao = string.IsNullOrWhiteSpace(tpacao) ? "I" : tpacao.Trim(),

            // CONFIG operacional (não hardcoded), com máscara.
            CnpjArmazem = FormatoWms.Documento(_operacional.CnpjArmazem),
            CnpjProprietaria = FormatoWms.Documento(_operacional.CnpjDepositante),
            Deposito = _operacional.Deposito,

            // Campos fixos vêm dos defaults do DTO.
            // A CONFIRMAR (msg usuário): campo "indireto" — usuário indicou "sempre IN"
            // (INDIRETO), hoje default pode estar "CL". Validar na Etapa 5/produção.
            // codigoempresa/siglaempresa/tpoperacao ainda a definir — ver TODOs no PayloadI10.
        };

        return new PayloadI10 { Empresa = new[] { empresa } };
    }

    /// <summary>
    /// Regra do campo <c>ie</c>: CPF sempre "ISENTO"; indIEDest 2 ou 9 também; senão,
    /// dest/IE normalizada (sem espaço, ponto, barra e hífen) quando preenchida e diferente
    /// de "ISENTO"; IE ausente/vazia resulta em "ISENTO".
    /// </summary>
    internal static string InscricaoEstadual(NotaFiscal nota)
    {
        const string Isento = "ISENTO";
        var doc = new string((nota.DestinatarioCnpj ?? string.Empty).Where(char.IsDigit).ToArray());
        if (doc.Length == 11)
        {
            return Isento;
        }

        var ind = (nota.DestinatarioIndIeDest ?? string.Empty).Trim();
        if (ind == "2" || ind == "9")
        {
            return Isento;
        }

        var ie = new string((nota.DestinatarioIe ?? string.Empty)
            .Where(c => !char.IsWhiteSpace(c) && c != '.' && c != '/' && c != '-').ToArray());
        return ie.Length == 0 || ie.Equals(Isento, StringComparison.OrdinalIgnoreCase) ? Isento : ie;
    }

    /// <inheritdoc />
    public string ConstruirJson(NotaFiscal nota) =>
        JsonSerializer.Serialize(Construir(nota), JsonWms.Opcoes);
}
