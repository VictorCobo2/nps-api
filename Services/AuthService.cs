using Dapper;
using DTOs;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Models;
using Models.Enums;
using Services;
using Services.Interfaces;
using System.Data;
using System.Data.Common;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace NpsApi.Services
{
    public class AuthService : ResponseService, IAuthService
    {
        private readonly IDbConnection _db;
        private readonly IConfiguration _cfg;

        public AuthService(IDbConnection db, IConfiguration cfg)
        {
            _db = db; _cfg = cfg;
        }

        public async Task<Response<LoginResultDto>> LoginAsync(string username, string password, string? ipAddress)
        {
            var user = await _db.QueryFirstOrDefaultAsync<User>(@"
                SELECT TOP 1 u.Id, u.Username, u.PasswordHash, u.PasswordSalt, u.IsActive,
                       u.FailedLoginCount, u.RoleId
                FROM dbo.[User] u
                WHERE u.Username = @Username", new { Username = username });

            if (user is null) return InfoResponse<LoginResultDto>(MessageConst.UserNotFound);

            if (!user.IsActive) return InfoResponse<LoginResultDto>(MessageConst.UserBlocked);

            if (!Verify(password, user.PasswordHash, user.PasswordSalt))
            {
                user.FailedLoginCount++;

                if (user.FailedLoginCount >= 3)
                {
                    await _db.ExecuteAsync(@"
                    UPDATE dbo.[User]
                    SET IsActive = 0,
                        BlockedAt = SYSDATETIME(),
                        FailedLoginCount = @Count,
                        UpdateAt = SYSDATETIME()
                    WHERE Id = @Id", new { Count = user.FailedLoginCount, user.Id });

                    return InfoResponse<LoginResultDto>(MessageConst.UserBlocked);
                }

                await _db.ExecuteAsync(@"
                UPDATE dbo.[User]
                SET FailedLoginCount = @Count,
                    UpdateAt = SYSDATETIME()
                WHERE Id = @Id", new { Count = user.FailedLoginCount, user.Id });

                return InfoResponse<LoginResultDto>(MessageConst.IncorrectData);
            }

            await _db.ExecuteAsync(@"UPDATE dbo.[User] SET FailedLoginCount=0, UpdateAt=SYSDATETIME() WHERE Id=@Id", new { user.Id });

            var token = BuildJwt(user.Id, user.Username, user.RoleId);

            var (refresh, refreshExp) = await IssueRefreshForUserAsync(user.Id, ipAddress, null);

            LoginResultDto loginResultDto = new LoginResultDto
            {
                AccessToken = token.Token,
                ExpiresAt = token.ExpiresAt,
                UserId = user.Id,
                Username = user.Username,
                RoleId = user.RoleId,
                RefreshToken = refresh,
                RefreshExpiresAt = refreshExp
            };


            return SuccessResponse(loginResultDto);
        }

        public async Task<Response<UserCreatedDto>> RegisterAsync(RegisterUserDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
                return InfoResponse<UserCreatedDto>(MessageConst.InvalidData);

            if (dto.Password.Length < 8)
                return InfoResponse<UserCreatedDto>("La contraseña debe tener al menos 8 caracteres.");

            var duplicated = await _db.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM dbo.[User] WHERE Username = @Username",
                new { dto.Username });
            if (duplicated > 0)
                return InfoResponse<UserCreatedDto>(MessageConst.UserAlreadyExists);

            var (hash, salt) = PasswordHasher.HashPassword(dto.Password);

            const string sql = @"
            INSERT INTO dbo.[User] (Username, PasswordHash, PasswordSalt, RoleId, IsActive, FailedLoginCount, CreatedAt, UpdateAt)
            OUTPUT INSERTED.Id, INSERTED.Username, INSERTED.RoleId, INSERTED.IsActive, INSERTED.CreatedAt
            VALUES (@Username, @PasswordHash, @PasswordSalt, @RoleId, 1, 0, SYSDATETIME(), SYSDATETIME());";

            try
            {
                var created = await _db.QuerySingleAsync<UserCreatedDto>(sql, new
                {
                    Username = dto.Username,
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    RoleId = RoleEnum.Voter
                });

                return SuccessResponse(created, "Usuario creado correctamente.");
            }
            catch (Exception ex)
            {
                return ErrorResponse<UserCreatedDto>($"Error al crear usuario: {ex.Message}");
            }
        }

        public async Task<Response<RefreshTokenResultDto>> RefreshAsync(RefreshTokenRequestDto dto, string? ipAddress, string? userAgent)
        {
            if (_db is DbConnection dbc && dbc.State != ConnectionState.Open)
                await dbc.OpenAsync();

            if (string.IsNullOrWhiteSpace(dto.RefreshToken))
                return InfoResponse<RefreshTokenResultDto>(MessageConst.IncorrectData);

            var tokenHash = Sha256(dto.RefreshToken);

            var row = await _db.QueryFirstOrDefaultAsync<RefreshRow>(@"
            SELECT TOP 1 rt.Id, rt.UserId, rt.ExpiresAt, rt.RevokedAt, u.Username, u.RoleId, u.IsActive
            FROM dbo.RefreshTokens rt
            JOIN dbo.[User] u ON u.Id = rt.UserId
            WHERE rt.TokenHash = @TokenHash", new { TokenHash = tokenHash });

            if (row is null)
                return InfoResponse<RefreshTokenResultDto>("Refresh token inválido.");

            if (row.RevokedAt != null)
                return InfoResponse<RefreshTokenResultDto>("Refresh token ya fue revocado.");

            if (row.ExpiresAt <= DateTime.UtcNow)
                return InfoResponse<RefreshTokenResultDto>("Refresh token expirado.");

            if (!row.IsActive)
                return InfoResponse<RefreshTokenResultDto>("Usuario bloqueado o inactivo.");

            var (newRefresh, newRefreshHash, newRefreshExp) = GenerateRefreshToken();
            using var tx = _db.BeginTransaction();

            try
            {
                await _db.ExecuteAsync(@"
                UPDATE dbo.RefreshTokens
                SET RevokedAt = SYSDATETIME(),
                    RevokedByIp = @Ip,
                    ReplacedByToken = @NewToken
                WHERE Id = @Id", new { Id = row.Id, Ip = ipAddress, NewToken = newRefresh }, tx);

                await _db.ExecuteAsync(@"
                INSERT INTO dbo.RefreshTokens(UserId, TokenHash, ExpiresAt, CreatedAt, CreatedByIp, UserAgent)
                VALUES(@UserId, @TokenHash, @ExpiresAt, SYSDATETIME(), @Ip, @Ua)",
                new { UserId = row.UserId, TokenHash = newRefreshHash, ExpiresAt = newRefreshExp, Ip = ipAddress, Ua = userAgent }, tx);

                var jwt = BuildJwt(row.UserId, row.Username, row.RoleId);

                tx.Commit();

                var payload = new RefreshTokenResultDto
                {
                    AccessToken = jwt.Token,
                    ExpiresAt = jwt.ExpiresAt,
                    RefreshToken = newRefresh,
                    RefreshExpiresAt = newRefreshExp
                };
                return SuccessResponse(payload, "Token renovado.");
            }
            catch (Exception ex)
            {
                tx.Rollback();
                return ErrorResponse<RefreshTokenResultDto>($"Error al refrescar token: {ex.Message}");
            }
        }

        public async Task<Response<bool>> RevokeAsync(RevokeRequestDto dto, string? ipAddress)
        {
            if (string.IsNullOrWhiteSpace(dto.RefreshToken))
                return InfoResponse<bool>(MessageConst.IncorrectData);

            var tokenHash = Sha256(dto.RefreshToken);
            var affected = await _db.ExecuteAsync(@"
            UPDATE dbo.RefreshTokens
            SET RevokedAt = COALESCE(RevokedAt, SYSDATETIME()),
                RevokedByIp = @Ip
            WHERE TokenHash = @TokenHash", new { TokenHash = tokenHash, Ip = ipAddress });

            if (affected == 0)
                return InfoResponse<bool>("Token no encontrado.");

            return SuccessResponse(true, "Token revocado.");
        }

        private static (string Token, byte[] Hash, DateTime ExpiresAt) GenerateRefreshToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(64);
            var token = Convert.ToBase64String(bytes);
            var hash = Sha256(token);
            var exp = DateTime.UtcNow.AddDays(14);
            return (token, hash, exp);
        }

        private static byte[] Sha256(string input)
        {
            using var sha = SHA256.Create();
            return sha.ComputeHash(Encoding.UTF8.GetBytes(input));
        }

        private (string Token, byte[] Hash, DateTime ExpiresAt) GenerateRefreshTokenFromSettings()
        {
            var days = int.Parse(_cfg["Jwt:RefreshTokenDays"] ?? "14");
            var (token, hash, _) = GenerateRefreshToken();
            return (token, hash, DateTime.UtcNow.AddDays(days));
        }

        private async Task<(string refreshToken, DateTime refreshExp)> IssueRefreshForUserAsync(int userId, string? ipAddress, string? userAgent)
        {
            var (token, hash, exp) = GenerateRefreshTokenFromSettings();

            await _db.ExecuteAsync(@"
            INSERT INTO dbo.RefreshTokens(UserId, TokenHash, ExpiresAt, CreatedAt, CreatedByIp, UserAgent)
            VALUES(@UserId, @TokenHash, @ExpiresAt, SYSDATETIME(), @Ip, @Ua)",
                new { UserId = userId, TokenHash = hash, ExpiresAt = exp, Ip = ipAddress, Ua = userAgent });

            return (token, exp);
        }

        private sealed class RefreshRow
        {
            public int Id { get; set; }
            public int UserId { get; set; }
            public DateTime ExpiresAt { get; set; }
            public DateTime? RevokedAt { get; set; }
            public string Username { get; set; } = default!;
            public int RoleId { get; set; }
            public bool IsActive { get; set; }
        }

        private (string Token, DateTime ExpiresAt) BuildJwt(int userId, string username, int role)
        {
            var issuer = _cfg["Jwt:Issuer"]!;
            var audience = _cfg["Jwt:Audience"]!;
            var secret = _cfg["Jwt:Secret"]!;
            var minutes = int.Parse(_cfg["Jwt:AccessTokenMinutes"] ?? "5");

            var creds = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim> {
                new(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new(ClaimTypes.Name, username),
                new(ClaimTypes.Role, role.ToString())
            };

            var now = DateTime.UtcNow;
            var exp = now.AddMinutes(minutes);

            var jwt = new JwtSecurityToken(issuer, audience, claims, now, exp, creds);
            var token = new JwtSecurityTokenHandler().WriteToken(jwt);
            return (token, exp);
        }

        private static bool Verify(string plain, byte[] hash, byte[] salt)
        {
            using var pbkdf2 = new Rfc2898DeriveBytes(plain, salt, 100_000, HashAlgorithmName.SHA256);
            var computed = pbkdf2.GetBytes(hash.Length);
            return CryptographicOperations.FixedTimeEquals(hash, computed);
        }
    }
}
