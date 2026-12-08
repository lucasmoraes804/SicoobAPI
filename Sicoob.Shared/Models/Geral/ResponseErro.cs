namespace Sicoob.Shared.Models.Geral;

using Simple.API;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;

public class ErroRequisicaoErrors : IErroRequisicao
{
    public Erros[]? errors { get; set; }
    public string ObterMensagemErroCode()
    {
        return errors is null
            ? string.Empty
            : string.Join("; ", errors.Select(m => m.codigo + " " + (m.title != m.detail ? m.title + " " + m.detail : m.detail)));
    }
    public string ObterMensagemErro()
    {
        return errors is null
            ? string.Empty
            : string.Join("; ", errors.Select(m => m.title != m.detail ? m.title + " " + m.detail : m.detail));
    }
    
    public class  Erros
    {
        public string title { get; set; }
        public string detail { get; set; }
        public int codigo { get; set; }
    }
}

public class ErroRequisicaoMensagens : IErroRequisicao
{
    public Mensagens[]? mensagens { get; set; }

    public string ObterMensagemErro()
    {
        return mensagens is null ? string.Empty : string.Join("; ", mensagens.Select(m => m.mensagem));
    }

    public class Mensagens
    {
        public string mensagem { get; set; }
        public int codigo { get; set; }
    }
}
public class ErroRequisicaoException : Exception
{
    /// <summary>
    /// Limite de caracteres do corpo da resposta em <see cref="ObterDetalhes"/>
    /// </summary>
    public const int MaxCaracteresConteudoDetalhes = 2000;

    public IErroRequisicao DadosErro { get; }

    /// <summary>
    /// Status HTTP devolvido pelo Sicoob, quando a exceção foi criada a partir da resposta
    /// </summary>
    public HttpStatusCode? StatusCode { get; }

    public string? ReasonPhrase { get; }

    /// <summary>
    /// Corpo cru da resposta de erro, como veio do Sicoob
    /// </summary>
    public string? ConteudoResposta { get; }

    /// <summary>
    /// Método e URL da requisição que falhou (sem cabeçalhos: o token não aparece aqui)
    /// </summary>
    public string? Requisicao { get; }

    public ErroRequisicaoException(IErroRequisicao erro)
        : base(erro.ObterMensagemErro())
    {
        DadosErro = erro;
    }

    public ErroRequisicaoException(IErroRequisicao erro, Response response)
        : base(erro.ObterMensagemErro())
    {
        DadosErro = erro;
        StatusCode = response.StatusCode;
        ReasonPhrase = response.ReasonPhrase;
        ConteudoResposta = response.ErrorResponseData;
        var request = response.RequestMessage;
        if (request is not null)
            Requisicao = request.Method + " " + request.RequestUri;
    }

    public ErroRequisicaoException(ErroRequisicaoMensagens erro, Exception innerException)
        : base(erro.ObterMensagemErro(), innerException)
    {
        DadosErro = erro;
    }

    /// <summary>
    /// Resumo para log: status, requisição, mensagem e corpo da resposta (truncado em
    /// <see cref="MaxCaracteresConteudoDetalhes"/>). Serve para o erro que vem sem mensagem,
    /// como a recusa do gateway, que de outra forma chega só como o nome da exceção
    /// </summary>
    public string ObterDetalhes()
    {
        var partes = new List<string>();
        if (StatusCode is not null)
            partes.Add("HTTP " + (int)StatusCode + (string.IsNullOrWhiteSpace(ReasonPhrase) ? "" : " " + ReasonPhrase));
        if (!string.IsNullOrWhiteSpace(Requisicao))
            partes.Add(Requisicao!);
        if (!string.IsNullOrWhiteSpace(Message))
            partes.Add("Mensagem: " + Message);

        if (string.IsNullOrWhiteSpace(ConteudoResposta))
            partes.Add("Resposta: (vazia)");
        else
            partes.Add("Resposta: " + (ConteudoResposta!.Length > MaxCaracteresConteudoDetalhes
                ? ConteudoResposta.Substring(0, MaxCaracteresConteudoDetalhes) + "..."
                : ConteudoResposta));

        return string.Join(" | ", partes);
    }
}

public interface IErroRequisicao
{
    string ObterMensagemErro();
}