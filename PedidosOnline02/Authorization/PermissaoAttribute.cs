using Microsoft.AspNetCore.Authorization;

namespace PedidosOnline02.Authorization
{
    public class PermissaoAttribute : AuthorizeAttribute
    {
        public PermissaoAttribute(string tela, string acao)
        {
            Policy = $"Permissao:{tela}:{acao}";
        }
    }
}