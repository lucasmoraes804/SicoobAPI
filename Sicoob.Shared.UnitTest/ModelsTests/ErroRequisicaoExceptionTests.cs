using Sicoob.Shared.Models.Geral;
using Simple.API;
using System;
using System.Net;
using System.Net.Http;
using Xunit;

namespace Sicoob.Shared.UnitTest.ModelsTests
{
    /// <summary>
    /// A exceção criada a partir da resposta guarda status, requisição e corpo cru, para que o erro sem
    /// mensagem (recusa do gateway) não chegue ao log só como o nome do tipo. A Message continua igual:
    /// quem consome a lib decide retry pela mensagem vazia.
    /// </summary>
    public class ErroRequisicaoExceptionTests
    {
        private const string Url = "https://api.sicoob.com.br/cobranca-bancaria/v3/boletos/segunda-via?nossoNumero=123";

        private static Response<object> CriarResposta(HttpStatusCode status, string corpo)
        {
            var http = new HttpResponseMessage(status)
            {
                ReasonPhrase = "Forbidden",
                RequestMessage = new HttpRequestMessage(HttpMethod.Get, Url),
                Content = new StringContent(corpo),
            };
            return Response<object>.Build(http, http.Content.Headers, null!, corpo, DateTime.Now);
        }

        [Fact]
        public void Construtor_RespostaDoGatewaySemMensagem_GuardaStatusRequisicaoECorpo()
        {
            const string corpo = "{\"message\":\"Not registered to plan\"}";

            var ex = new ErroRequisicaoException(new ErroRequisicaoErrors(), CriarResposta(HttpStatusCode.Forbidden, corpo));

            Assert.Equal(string.Empty, ex.Message);
            Assert.Equal(HttpStatusCode.Forbidden, ex.StatusCode);
            Assert.Equal("Forbidden", ex.ReasonPhrase);
            Assert.Equal(corpo, ex.ConteudoResposta);
            Assert.Equal("GET " + Url, ex.Requisicao);
            Assert.Equal("HTTP 403 Forbidden | GET " + Url + " | Resposta: " + corpo, ex.ObterDetalhes());
        }

        [Fact]
        public void ObterDetalhes_ErroDeNegocio_IncluiMensagem()
        {
            var erro = new ErroRequisicaoMensagens
            {
                mensagens = new[] { new ErroRequisicaoMensagens.Mensagens { mensagem = "Boleto não encontrado", codigo = 5001 } }
            };
            const string corpo = "{\"mensagens\":[{\"mensagem\":\"Boleto não encontrado\",\"codigo\":5001}]}";

            var ex = new ErroRequisicaoException(erro, CriarResposta(HttpStatusCode.BadRequest, corpo));

            Assert.Equal("Boleto não encontrado", ex.Message);
            Assert.Equal("HTTP 400 Forbidden | GET " + Url + " | Mensagem: Boleto não encontrado | Resposta: " + corpo, ex.ObterDetalhes());
        }

        [Fact]
        public void ObterDetalhes_CorpoMaiorQueLimite_Trunca()
        {
            var corpo = new string('x', ErroRequisicaoException.MaxCaracteresConteudoDetalhes + 10);

            var ex = new ErroRequisicaoException(new ErroRequisicaoErrors(), CriarResposta(HttpStatusCode.Forbidden, corpo));

            Assert.EndsWith(" | Resposta: " + new string('x', ErroRequisicaoException.MaxCaracteresConteudoDetalhes) + "...", ex.ObterDetalhes());
            Assert.Equal(corpo, ex.ConteudoResposta);
        }

        [Fact]
        public void ObterDetalhes_SemResposta_IndicaRespostaVazia()
        {
            var ex = new ErroRequisicaoException(new ErroRequisicaoErrors());

            Assert.Null(ex.StatusCode);
            Assert.Equal("Resposta: (vazia)", ex.ObterDetalhes());
        }
    }
}
