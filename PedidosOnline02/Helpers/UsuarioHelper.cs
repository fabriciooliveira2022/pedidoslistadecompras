using System.Security.Claims;

namespace PedidosOnline02.Helpers
{
    public static class UsuarioHelper
    {
        public static int? GetUsuarioId(ClaimsPrincipal user)
        {
            var idClaim = user?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(idClaim, out var id) ? id : (int?)null;
        }
    }
}
