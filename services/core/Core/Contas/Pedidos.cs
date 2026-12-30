using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Core.Locadoras;

namespace Core.Contas;

public record PedidoCadastro(
    [TamanhoAparado(2, 100, ErrorMessage = "Informe seu nome (2 a 100 caracteres).")] string Nome,
    [TamanhoAparado(2, 100, ErrorMessage = "Informe o nome da locadora (2 a 100 caracteres).")] string NomeLocadora,
    [EmailValido] string Email,
    [SenhaValida] string Senha);

public record PedidoCadastroConvite(
    [TamanhoAparado(2, 100, ErrorMessage = "Informe seu nome (2 a 100 caracteres).")] string Nome,
    [EmailValido] string Email,
    [SenhaValida] string Senha);

public record PedidoConvite([EmailValido] string Email);

public record PedidoEntrar([EmailValido] string Email, [SenhaValida] string Senha);

public record PedidoCodigo(
    [Required(ErrorMessage = "O código tem 6 dígitos."), RegularExpression("[0-9]{6}", ErrorMessage = "O código tem 6 dígitos.")] string Codigo);

public record PedidoConta(
    [TamanhoAparado(2, 100, ErrorMessage = "Informe seu nome (2 a 100 caracteres).")] string Nome);

public record PedidoSenha([SenhaValida] string SenhaAtual, [SenhaValida] string NovaSenha);

public record PedidoLocadora(
    [TamanhoAparado(2, 100, ErrorMessage = "Informe o nome da locadora (2 a 100 caracteres).")] string Nome,
    [CnpjValido] string? Cnpj,
    [MaxLength(300, ErrorMessage = "O endereço pode ter até 300 caracteres.")] string? Endereco,
    [SemanasCaucaoValidas] decimal SemanasCaucao,
    uint Versao);

public record PedidoExcluirLocadora(string ConfirmacaoNome);

// Resposta do uso normal: 200 com ok true, ou ok false com o motivo e a mensagem para a tela.
public record Resultado(
    bool Ok,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Motivo = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Mensagem = null)
{
    public static Resultado Falha(string motivo, string mensagem) => new(false, motivo, mensagem);
}

// Obrigatório, com o tamanho contado sem os espaços das pontas.
public class TamanhoAparadoAttribute(int minimo, int maximo) : ValidationAttribute
{
    public override bool IsValid(object? valor) =>
        valor is string texto && texto.Trim().Length >= minimo && texto.Trim().Length <= maximo;
}

public class SemanasCaucaoValidasAttribute() : ValidationAttribute("Escolha de 1 a 4 semanas, em passos de meia semana.")
{
    public override bool IsValid(object? valor) => valor is decimal semanas and >= 1 and <= 4 && semanas * 2 % 1 == 0;
}

public class EmailValidoAttribute() : ValidationAttribute("Informe um e-mail válido.")
{
    public override bool IsValid(object? valor) =>
        valor is string texto && texto.Trim() is { Length: > 0 and <= 256 } email
        && !email.Any(char.IsWhiteSpace) && new EmailAddressAttribute().IsValid(email);
}

public class SenhaValidaAttribute() : ValidationAttribute("A senha precisa ter de 10 a 128 caracteres.")
{
    public override bool IsValid(object? valor) => valor is string { Length: >= 10 and <= 128 };
}
