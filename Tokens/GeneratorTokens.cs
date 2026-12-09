using AppVidaSana.KeyToken;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.JsonWebTokens;
using System.Security.Claims;
using System.Text;

namespace AppVidaSana.Tokens
{
    public static class GeneratorTokens
    {
        public static string Tokens(string keyToken, Claim[] claims, DateTime durationToken)
        {
            var tokenHandler = new JsonWebTokenHandler();
            var keyBytes = Encoding.ASCII.GetBytes(keyToken);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = durationToken,
                Issuer = KeyTokenEnv.GetTokenIssuerEnv(),
                Audience = KeyTokenEnv.GetTokenAudienceEnv(),
                SigningCredentials = new(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256Signature)
            };

            return tokenHandler.CreateToken(tokenDescriptor);
        }

        public static async Task<ClaimsPrincipal> GetPrincipalFromToken(string token, string keyToken)
        {
            var key = Encoding.ASCII.GetBytes(keyToken);
            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            var tokenHandler = new JsonWebTokenHandler();
            var result = await tokenHandler.ValidateTokenAsync(token, tokenValidationParameters);

            if (!result.IsValid)
            {
                throw new SecurityTokenException(
                    "Invalid token");
            }

            var jwtSecurityToken = result.SecurityToken as JsonWebToken;

            if (jwtSecurityToken == null || !jwtSecurityToken.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
            {
                throw new SecurityTokenException("Invalid token");
            }

            return new ClaimsPrincipal(result.ClaimsIdentity);
        }
    }
}
