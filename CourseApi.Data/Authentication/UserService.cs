using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using CourseApi.Application.Authentication;
using CourseApi.Application.Authentication.DTOs;
using CourseApi.Application.Interfaces.Services;
using CourseApi.Data.Persistency.Repositories;
using CourseApi.Domain.Entities;
using CourseApi.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CourseApi.Data.Authentication
{
    public class UserService(ILogger<UserService> logger, IHttpContextAccessor httpContext, UserManager<User> userManager, ApplicationContext dbContext, ITokenProvider tokenProvider) : IUserService
    {

        public async Task<User?> FindUser(string email)
        {
            User? requestedUser = await userManager.FindByEmailAsync(email);
            return requestedUser;
        }

        public async Task RegisterUser(UserRegisterDto userCredentials, CancellationToken cancellationToken)
        {
            var strategy = dbContext.Database.CreateExecutionStrategy();

            using (logger.BeginScope(userCredentials.Email))
            {
                logger.LogInformation("User registration started.");

                await strategy.ExecuteAsync(async () =>
                    {
                        try
                        {
                            using var transaction = await dbContext.Database.BeginTransactionAsync();

                            User createdUser = new User(userCredentials.UserName)
                            {
                                Email = userCredentials.Email
                            };

                            var result = await userManager.CreateAsync(createdUser, userCredentials.Password);
                            if (!result.Succeeded)
                            {
                                logger.LogWarning("User registration failed.");
                                throw new ValidationException(string.Join(", ", result.Errors.Select(e => e.Description)));
                            }

                            List<Claim> userClaims = new List<Claim>
                            {
                            new Claim("Role", "User")
                            };

                            await userManager.AddClaimsAsync(createdUser, userClaims);
                            await transaction.CommitAsync();
                            logger.LogInformation("User registration succeed.");
                        }
                        catch (Exception)
                        {
                            throw;
                        }
                    });
            }

        }

        public async Task<TokensBearerDto> LoginUser(UserLoginDto userCredential, CancellationToken cancellationToken)
        {
            User? requestedUser = await userManager.FindByEmailAsync(userCredential.Email);

            var scopeValues = new Dictionary<string, object>
            {
                ["Email"] = userCredential?.Email!,
                ["Login"] = requestedUser?.UserName!
            };
            using (logger.BeginScope(scopeValues))
            {
                logger.LogInformation("User login started.");

                if (requestedUser is null)
                {
                    logger.LogWarning("User login failed.");
                    throw new UserNotFoundException("User with provided email address wasn't found. Please, register first", scopeValues);
                }

                var result = await userManager.CheckPasswordAsync(requestedUser, userCredential.Password);

                if (!result)
                {
                    logger.LogWarning("User login failed.");
                    throw new CredentialsException("Provided user credentials are incorrect.", scopeValues);
                }

                TokensBearerDto tokensBearer = await GenerateTokens(requestedUser);


                RefreshToken refreshToken = new()
                {
                    RefreshTokenId = Guid.NewGuid().ToString(),
                    Expiration = DateTime.UtcNow.AddMinutes(30),
                    Token = tokensBearer.RefreshToken,
                    User = requestedUser
                };

                dbContext.RefreshTokens.Add(refreshToken);

                await dbContext.SaveChangesAsync();

                logger.LogInformation("User logged in the system.");

                return tokensBearer;
            }
        }

        public async Task<TokensBearerDto> RefreshTokens(string refreshToken)
        {
            RefreshToken? requestedToken = await dbContext.RefreshTokens.SingleOrDefaultAsync(rt => rt.Token == refreshToken);

            var scopeValues = new Dictionary<string, object>()
            {
                ["refreshToken"] = requestedToken?.Token!,
            };

            using (logger.BeginScope(scopeValues))
            {
                logger.LogInformation("Refresh token refreshing started.");
                if (requestedToken is null || requestedToken.Expiration < DateTime.UtcNow)
                {
                    logger.LogWarning("Token refreshing failed.");
                    throw new Exception("Token expired.");
                }

                await dbContext.Entry<RefreshToken>(requestedToken).Reference(c => c.User).LoadAsync();

                User requestedUser = requestedToken.User;

                if (!CheckUser(requestedToken.UserId))
                {
                    logger.LogError("Id fraud detected.");
                    throw new InvalidOperationException("This operation is not permitted.");
                }

                await dbContext.RefreshTokens.Where(rt => rt.UserId == requestedToken.UserId).ExecuteDeleteAsync();

                TokensBearerDto tokensBearer = await GenerateTokens(requestedUser);

                requestedToken = new RefreshToken()
                {
                    RefreshTokenId = Guid.NewGuid().ToString(),
                    Expiration = DateTime.UtcNow.AddMinutes(30),
                    Token = tokensBearer.RefreshToken,
                    User = requestedUser
                };

                dbContext.RefreshTokens.Add(requestedToken);

                await dbContext.SaveChangesAsync();

                logger.LogInformation("Token refreshing succeed.");

                return tokensBearer;
            }

        }

        private async Task<TokensBearerDto> GenerateTokens(User user)
        {
            List<Claim> claims = (await userManager.GetClaimsAsync(user)).ToList();

            claims.AddRange([new Claim("Id", user.Id), new Claim("UserName", user.UserName!), new Claim("Email", user.Email!)]);

            string newAccessToken = tokenProvider.CreateAccessToken(claims);

            string newRefreshTokenString = tokenProvider.CreateRefreshToken();

            TokensBearerDto tokensBearer = new()
            {
                AccessToken = newAccessToken,
                RefreshToken = newRefreshTokenString
            };

            return tokensBearer;
        }

        private bool CheckUser(string userId) => httpContext.HttpContext!.User.FindFirstValue("Id") == userId;
    }
}