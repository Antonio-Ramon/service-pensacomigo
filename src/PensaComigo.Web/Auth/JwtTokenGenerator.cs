using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using PensaComigo.Application.Auth;
using PensaComigo.Domain.Entities;

namespace PensaComigo.Web.Auth;

/// <summary>
/// Emite o JWT PRÓPRIO com a MESMA chave/issuer/audience
/// que o <c>Program.cs</c> valida — assina aqui, valida lá.
/// </summary>
public class JwtTokenGenerator(IConfiguration config) : IJwtTokenGenerator
{
    public string Gerar(Usuario usuario)
    {
        var jwt = config.GetSection("Jwt");
        var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));
        var credenciais = new SigningCredentials(chave, SecurityAlgorithms.HmacSha256);

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.Email),
            // Minúsculo: RequireClaim compara STRING exata, e bool.ToString() dá "True".
            // Emitir "true" mantém o valor igual ao JSON e a policy legível.
            new("is_admin", usuario.IsAdmin ? "true" : "false"),
        ];

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: credenciais);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
