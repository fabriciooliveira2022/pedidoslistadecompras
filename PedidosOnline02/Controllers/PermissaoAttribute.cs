using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using PedidosOnline02.Data;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace PedidosOnline02.Security
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class PermissaoAttribute : ActionFilterAttribute
    {
        private readonly string _tela;
        private readonly string _acao;

        public PermissaoAttribute(string tela, string acao)
        {
            _tela = tela?.Trim().ToLower();
            _acao = acao?.Trim().ToLower();
        }

        public override async Task OnActionExecutionAsync(
            ActionExecutingContext context,
            ActionExecutionDelegate next)
        {
            var user = context.HttpContext.User;

            // 🔒 NÃO LOGADO
            if (!user.Identity.IsAuthenticated)
            {
                context.Result = new RedirectToActionResult("Login", "Auth", null);
                return;
            }

            // 🔹 ID DO USUÁRIO
            var idClaim = user.Claims.FirstOrDefault(c =>
                c.Type == "Id" || c.Type == ClaimTypes.NameIdentifier);

            if (idClaim == null || !int.TryParse(idClaim.Value, out int usuarioId))
            {
                context.Result = new RedirectToActionResult("Login", "Auth", null);
                return;
            }

            var db = context.HttpContext.RequestServices.GetService(typeof(AppDbContext)) as AppDbContext;

            if (db == null)
            {
                context.Result = new StatusCodeResult(500);
                return;
            }

            // 🟢 ADMIN = ACESSO TOTAL
            if (user.IsInRole("Administrador"))
            {
                await next();
                return;
            }

            // 🔹 USUÁRIO ATIVO
            var usuarioAtivo = await db.Usuarios
                .AsNoTracking()
                .AnyAsync(u => u.Id == usuarioId && u.Ativo);

            if (!usuarioAtivo)
            {
                context.Result = new RedirectToActionResult("Login", "Auth", null);
                return;
            }

            // 🔐 PERMISSÃO
            var permissao = await db.Permissoes
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.UsuarioId == usuarioId &&
                    p.Tela.ToLower().Trim() == _tela
                );

            if (permissao == null)
            {
                context.Result = new RedirectToActionResult("AcessoNegado", "Auth", null);
                return;
            }

            bool permitido = _acao switch
            {
                "visualizar" => permissao.PodeVisualizar,
                "inserir" => permissao.PodeInserir,
                "editar" => permissao.PodeEditar,
                "excluir" => permissao.PodeExcluir,
                _ => false
            };

            if (!permitido)
            {
                context.Result = new RedirectToActionResult("AcessoNegado", "Auth", null);
                return;
            }

            await next();
        }
    }
}