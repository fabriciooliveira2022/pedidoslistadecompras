param(
    [string]$ProjectRoot = (Get-Location).Path
)

# Cria helper se não existir
$helperPath = Join-Path $ProjectRoot "PedidosOnline02/Helpers/UsuarioHelper.cs"
if (!(Test-Path $helperPath)) {
    New-Item -ItemType Directory -Force -Path (Split-Path $helperPath) | Out-Null
    $helperContent = @'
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
'@
    Set-Content -LiteralPath $helperPath -Value $helperContent -Encoding utf8
    Write-Host "Criado helper: $helperPath"
} else {
    Write-Host "Helper já existe: $helperPath"
}

# Padrões de substituição (cobre os casos mais comuns)
$replacements = @{
    'context.HttpContext.Session.GetInt32("UsuarioId")' = 'PedidosOnline02.Helpers.UsuarioHelper.GetUsuarioId(context.HttpContext.User)'
    'Request.HttpContext.Session.GetInt32("UsuarioId")' = 'PedidosOnline02.Helpers.UsuarioHelper.GetUsuarioId(Request.HttpContext.User)'
    'HttpContext.Session.GetInt32("UsuarioId")' = 'PedidosOnline02.Helpers.UsuarioHelper.GetUsuarioId(HttpContext.User)'
}

# Procura e substitui em todos os .cs
Get-ChildItem -Path $ProjectRoot -Recurse -Include *.cs -ErrorAction SilentlyContinue | ForEach-Object {
    $file = $_.FullName
    $text = Get-Content -Raw -LiteralPath $file -ErrorAction Continue
    if ($null -eq $text) { return }

    $original = $text
    foreach ($pattern in $replacements.Keys) {
        $text = $text -replace [regex]::Escape($pattern), $replacements[$pattern]
    }

    if ($text -ne $original) {
        Copy-Item -LiteralPath $file -Destination ($file + ".bak") -Force
        Set-Content -LiteralPath $file -Value $text -Encoding utf8
        Write-Host "Atualizado: $file"
    }
}
