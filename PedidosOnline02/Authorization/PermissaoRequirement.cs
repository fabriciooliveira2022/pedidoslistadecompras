using Microsoft.AspNetCore.Authorization;

namespace PedidosOnline02.Authorization
{
    public class PermissaoRequirement : IAuthorizationRequirement
    {
        public string Tela { get; }
        public string Acao { get; }

        public PermissaoRequirement(string tela, string acao)
        {
            Tela = tela;
            Acao = acao;
        }
    }
}