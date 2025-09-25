using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RedMangoApi.Data;
using RedMangoApi.Models;
using RedMangoApi.Models.DTO;
using RedMangoApi.Services;
using RedMangoApi.Utility;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;

namespace RedMangoApi.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private ApplicationDbContext _context;
        private ApplicationResponse _response;
        private UserManager<ApplicationUser> _userManager;
        private RoleManager<IdentityRole> _roleManager;
        private string _secretKey;
        public AuthController(ApplicationDbContext context, IConfiguration configuration, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _response = new ApplicationResponse();
            _secretKey = configuration.GetValue<string>("ApiSettings:Secret");
            _userManager = userManager;
            _roleManager = roleManager;
        }

        [HttpPost("register")]
        public async Task<ActionResult<ApplicationResponse>> Register([FromBody] RegisterRequestDTO registerRequestModel)
        {
            try
            {
                ApplicationUser userFromDb = _context.ApplicationUsers.FirstOrDefault(u => string.Equals(u.UserName.ToLower(), registerRequestModel.UserName));

                if (userFromDb != null) {
                    _response.IsSuccess = false;
                    _response.Errors = new List<string>() { "User Already Exist" };
                    _response.StatusCode = HttpStatusCode.BadRequest;

                    return BadRequest(_response);
                }

                var user = new ApplicationUser() { 
                    Name = registerRequestModel.Name,
                    UserName = registerRequestModel.UserName,
                    Email = registerRequestModel.Email,
                    NormalizedEmail = registerRequestModel.Email.ToUpper()
                };

                var result = await _userManager.CreateAsync(user, registerRequestModel.Password);

                if (result.Succeeded) {

                    if (!_roleManager.RoleExistsAsync(SD.Admin_Role).GetAwaiter().GetResult()) {
                        await _roleManager.CreateAsync(new IdentityRole(SD.Admin_Role ));
                        await _roleManager.CreateAsync(new IdentityRole(SD.Customer_Role));
                    }

                    if (registerRequestModel.Role == SD.Admin_Role) {
                        await _userManager.AddToRoleAsync(user, SD.Admin_Role);
                    }
                    else
                    {
                        await _userManager.AddToRoleAsync(user, SD.Customer_Role);
                    }

                    _response.IsSuccess = true;
                    _response.StatusCode = HttpStatusCode.OK;
                    return Ok(_response);
                }
            }
            catch (Exception ex) {
            
            }

            _response.IsSuccess = false;
            _response.Errors = new List<string>() { "Error while registring" };
            _response.StatusCode = HttpStatusCode.BadRequest;
            return BadRequest(_response);
        }

        [HttpPost("Login")]
        public async Task<ActionResult<ApplicationResponse>> Login([FromBody] LoginRequestDTO loginRequest)
        {
            try
            {
                var userFromDb = await _context.ApplicationUsers.FirstOrDefaultAsync(u => u.UserName.ToLower() == loginRequest.UserName.ToLower());

                bool isValid = await _userManager.CheckPasswordAsync(userFromDb, loginRequest.Password);

                if(isValid == false)
                {
                    _response.IsSuccess = false;
                    _response.StatusCode = HttpStatusCode.BadRequest;
                    _response.Errors.Add("Username or password incorrect" );
                    return BadRequest(_response);
                }

                var roles = await _userManager.GetRolesAsync(userFromDb);

                JwtSecurityTokenHandler tokenHandler = new();

                byte[] key = Encoding.ASCII.GetBytes(_secretKey);

                SecurityTokenDescriptor tokenDescriptor = new SecurityTokenDescriptor()
                {

                    Subject = new System.Security.Claims.ClaimsIdentity(new Claim[]
                    {
                        new Claim("fullName", userFromDb.Name),
                        new Claim("id", userFromDb.Id),
                        new Claim(ClaimTypes.Email, userFromDb.Email),
                        new Claim(ClaimTypes.Role, roles.FirstOrDefault())
                    }),
                    Expires = DateTime.UtcNow.AddDays(7),
                    SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
                };

                SecurityToken token = tokenHandler.CreateToken(tokenDescriptor);

                LoginResponseDTO loginResponseDTO = new LoginResponseDTO()
                {
                    Email = userFromDb.Email,
                    Token = tokenHandler.WriteToken(token)
                };

                if(loginResponseDTO.Email == null || string.IsNullOrEmpty(loginResponseDTO.Token))
                {
                    _response.IsSuccess = false;
                    _response.StatusCode = HttpStatusCode.BadRequest;
                    _response.Errors.Add("Username or password incorrect");
                    return BadRequest(_response);
                }

                _response.IsSuccess = true;
                _response.StatusCode = HttpStatusCode.OK;
                _response.Result = loginResponseDTO;
                return Ok(_response);

            }
            catch (Exception ex) { 
            
            }

            _response.IsSuccess = false;
            _response.Errors = new List<string>() { "Error while login" };
            _response.StatusCode = HttpStatusCode.BadRequest;
            return BadRequest(_response);
        }
    }
}
