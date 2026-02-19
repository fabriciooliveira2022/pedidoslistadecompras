using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using PedidosOnline02.Data;

public class PermissaoAttribute : TypeFilterAttribute
{
    public PermissaoAttribute(string tela, string acao) : base(typeof(PermissaoFilter))
    {
        Arguments = new object[] { tela, acao };
    }
}

public class PermissaoFilter : IAsyncActionFilter
{
    private readonly AppDbContext _db;
    private readonly string _tela;
    private readonly string _acao;

    public PermissaoFilter(AppDbContext db, string tela, string acao)
    {
        _db = db;
        _tela = tela;
        _acao = acao;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;
        if (user?.Identity == null || !user.Identity.IsAuthenticated)
        {
            context.Result = new RedirectToActionResult("Login", "Auth", null);
            return;
        }

        // Fallback: also check session if present (backwards compatibility)
        var idClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        int? usuarioId = null;
        if (int.TryParse(idClaim, out var parsedId))
        {
            usuarioId = parsedId;
        }
        else if (context.HttpContext.Session != null)
        {
            usuarioId = context.HttpContext.Session.GetInt32("UsuarioId");
        }

        if (usuarioId == null)
        {
            context.Result = new RedirectToActionResult("Login", "Auth", null);
            return;
        }

        var perm = await _db.Permissoes
            .AsNoTracking()
            .FirstOrDefaultAsync(p =>
                p.UsuarioId == usuarioId &&
                p.Tela == _tela);

        bool autorizado = _acao switch
        {
            "Visualizar" => perm?.PodeVisualizar == true,
            "Inserir" => perm?.PodeInserir == true,
            "Editar" => perm?.PodeEditar == true,
            "Excluir" => perm?.PodeExcluir == true,
            _ => false
        };

        if (!autorizado)
        {
            context.Result = new ForbidResult();
            return;
        }

        await next();
    }
}