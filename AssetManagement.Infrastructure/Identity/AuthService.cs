using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Configuration;

namespace AssetManagement.Infrastructure.Identity
{
    public class AuthService : IAuthService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IConfiguration _configuration;

        public AuthService(IUnitOfWork unitOfWork, IConfiguration configuration)
        {
            _unitOfWork = unitOfWork;
            _configuration = configuration;
        }

        public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request)
        {
            var user = (await _unitOfWork.Repository<User>().GetAsync(u => u.Email == request.Email, true))
                       .FirstOrDefault();

            if (user == null) return null;

            if (!VerifyPassword(request.Password, user.PasswordHash))
                return null;

            var role = await _unitOfWork.Repository<Role>().GetByIdAsync(user.RoleId);
            var accessToken = GenerateAccessToken(user, role?.Name ?? "Employee");
            var refreshToken = GenerateRefreshToken();

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);
            await _unitOfWork.CompleteAsync();

            // Resolve branch name if user is branch-scoped
            string? branchName = null;
            if (user.BranchId.HasValue)
            {
                var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(user.BranchId.Value);
                branchName = branch?.Name;
            }

            return new LoginResponseDto
            {
                Id = user.Id,
                Email = user.Email,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                Role = role?.Name ?? "Employee",
                Scope = user.Scope ?? "BRANCH",
                ScopeTargetId = user.ScopeTargetId,
                BranchId = user.BranchId,
                BranchName = branchName,
                MustChangePassword = user.MustChangePassword
            };
        }

        public async Task<LoginResponseDto?> RefreshTokenAsync(RefreshTokenRequestDto request)
        {
            var principal = GetPrincipalFromExpiredToken(request.AccessToken);
            var email = principal.Identity?.Name;

            var user = (await _unitOfWork.Repository<User>().GetAsync(u => u.Email == email, true))
                       .FirstOrDefault();

            if (user == null || user.RefreshToken != request.RefreshToken || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
                return null;

            var role = await _unitOfWork.Repository<Role>().GetByIdAsync(user.RoleId);
            var newAccessToken = GenerateAccessToken(user, role?.Name ?? "Employee");
            var newRefreshToken = GenerateRefreshToken();

            user.RefreshToken = newRefreshToken;
            await _unitOfWork.CompleteAsync();

            string? branchName = null;
            if (user.BranchId.HasValue)
            {
                var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(user.BranchId.Value);
                branchName = branch?.Name;
            }

            return new LoginResponseDto
            {
                Id = user.Id,
                Email = user.Email,
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken,
                Role = role?.Name ?? "Employee",
                Scope = user.Scope ?? "BRANCH",
                ScopeTargetId = user.ScopeTargetId,
                BranchId = user.BranchId,
                BranchName = branchName,
                MustChangePassword = user.MustChangePassword
            };
        }

        public string HashPassword(string password)
        {
            // Simple hashing using SHA256 for demo; in production use BCrypt or Argon2
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        public bool VerifyPassword(string password, string hash)
        {
            return HashPassword(password) == hash;
        }

        private string GenerateAccessToken(User user, string role)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Email),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Role, role),
                new Claim("CompanyId", user.CompanyId.ToString())
            };
            
            // Add Scope claims if they exist on user
            if (!string.IsNullOrEmpty(user.Scope))
            {
                claims.Add(new Claim("Scope", user.Scope));
            }
            
            if (user.ScopeTargetId.HasValue)
            {
                claims.Add(new Claim("ScopeTargetId", user.ScopeTargetId.Value.ToString()));
            }

            if (user.BranchId.HasValue)
            {
                claims.Add(new Claim("BranchId", user.BranchId.Value.ToString()));
            }

            var token = new JwtSecurityToken(
                _configuration["Jwt:Issuer"],
                _configuration["Jwt:Audience"],
                claims,
                expires: DateTime.UtcNow.AddMinutes(double.Parse(_configuration["Jwt:DurationInMinutes"]!)),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private string GenerateRefreshToken()
        {
            var randomNumber = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

        private ClaimsPrincipal GetPrincipalFromExpiredToken(string token)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateAudience = false,
                ValidateIssuer = false,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateLifetime = false // Here we are validating an expired token
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out SecurityToken securityToken);
            var jwtSecurityToken = securityToken as JwtSecurityToken;
            if (jwtSecurityToken == null || !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
                throw new SecurityTokenException("Invalid token");

            return principal;
        }
    }
}

