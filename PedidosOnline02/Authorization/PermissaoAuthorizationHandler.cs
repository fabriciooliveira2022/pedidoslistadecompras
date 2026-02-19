using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace PedidosOnline02.Authorization
{
    public class PermissaoAuthorizationHandler
        : AuthorizationHandler<PermissaoRequirement>
    {
        protected override Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            PermissaoRequirement requirement)
        {
            // 🔓 ADMINISTRADOR PASSA DIRETO
            if (context.User.IsInRole("Administrador"))
            {
                context.Succeed(requirement);
                return Task.CompletedTask;
            }

            var permissoes = context.User.Claims
                .Where(c => c.Type == "Permissao")
                .Select(c => c.Value);

            if (permissoes.Contains($"{requirement.Tela}:{requirement.Acao}"))
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }
}