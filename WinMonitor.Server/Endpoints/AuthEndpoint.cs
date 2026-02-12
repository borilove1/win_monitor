using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using WinMonitor.Server.Auth;

namespace WinMonitor.Server.Endpoints
{
    public static class AuthEndpoint
    {
        public static void MapAuthEndpoints(this WebApplication app)
        {
            app.MapPost("/api/auth/login", ([FromBody] LoginRequest request,
                IOptions<SecurityConfig> securityOptions) =>
            {
                var security = securityOptions.Value;
                var user = security.Users.FirstOrDefault(u =>
                    string.Equals(u.Username, request.Username, StringComparison.OrdinalIgnoreCase));

                if (user == null)
                    return Results.Json(new { error = "사용자를 찾을 수 없습니다." }, statusCode: 401);

                // 비밀번호 검증 (해시가 비어있으면 초기 설정 → 평문 비교 후 해시 저장)
                if (string.IsNullOrEmpty(user.PasswordHash))
                {
                    // 초기 비밀번호: username과 동일 (최초 로그인 후 변경 권장)
                    if (request.Password != request.Username)
                        return Results.Json(new { error = "비밀번호가 일치하지 않습니다." }, statusCode: 401);
                }
                else
                {
                    var hash = JwtHelper.HashPassword(request.Password);
                    if (hash != user.PasswordHash)
                        return Results.Json(new { error = "비밀번호가 일치하지 않습니다." }, statusCode: 401);
                }

                var token = JwtHelper.GenerateToken(
                    user.Username, user.Role, user.BranchScope,
                    security.JwtSecret, security.JwtExpirationHours);

                return Results.Ok(new
                {
                    token,
                    username = user.Username,
                    role = user.Role,
                    branchScope = user.BranchScope,
                    expiresIn = security.JwtExpirationHours * 3600
                });
            });

            app.MapGet("/api/auth/me", (HttpContext context) =>
            {
                var user = context.User;
                if (user?.Identity?.IsAuthenticated != true)
                    return Results.Unauthorized();

                return Results.Ok(new
                {
                    username = user.Identity.Name,
                    role = user.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value,
                    branchScope = user.FindFirst("BranchScope")?.Value
                });
            });
        }
    }

    public class LoginRequest
    {
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
    }
}
