using Forma.Application.DTOs.Auth;
using Forma.Application.Exceptions;
using Forma.Application.Interfaces;
using Forma.Application.Services;
using Forma.Domain.Entities;
using Forma.Domain.Exceptions;
using Forma.Domain.Interfaces;
using NSubstitute;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Forma.Tests.Services;

public class AuthServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenGenerator _tokens = Substitute.For<ITokenGenerator>();
    private readonly IOtpService _otp = Substitute.For<IOtpService>();
    private readonly IEmailSender _email = Substitute.For<IEmailSender>();
    private readonly AuthService _sut;

    private static readonly DateTime Expiry = new(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);

    public AuthServiceTests()
    {
        _sut = new AuthService(_users, _hasher, _tokens, _otp, _email);
    }

    private static User CreateUser() => new User()
    {
        Id = Guid.NewGuid(),
        FullName = "Test User",
        Email = "user@example.com",
        PasswordHash = "stored-hash"
    };

    [Fact]
    public async Task LoginAsync_ThrowsUnauthorized_WhenPasswordIsWrong()
    {
        var user = CreateUser();
        _users.GetByEmailAsync("user@example.com").Returns(user);
        _hasher.Verify("WrongPassword1", "stored-hash").Returns(false);

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(
            () => _sut.LoginAsync(new LoginRequest { Email = "user@example.com", Password = "WrongPassword1" }));

        Assert.Equal("Invalid email or password.", ex.Message);
        _tokens.DidNotReceive().GenerateToken(Arg.Any<User>());
    }

    [Fact]
    public async Task LoginAsync_ThrowsSameError_WhenEmailIsUnkown()
    {
        _users.GetByEmailAsync("nobody@example.com").Returns((User?)null);

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(
            () => _sut.LoginAsync(new LoginRequest { Email = "nobody@example.com", Password = "Password1" }));

        Assert.Equal("Invalid email or password.", ex.Message);
    }

    [Fact]
    public async Task RegisterAsync_ThrowsUnauthorized_WhenEmailIsNotVerified()
    {
        _otp.IsEmailVerified("new@example.com").Returns(false);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _sut.RegisterAsync(new RegisterRequest { Email = "new@example.com", Password = "Password1" }));

        await _users.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task RegisterAsync_ThrowsConflict_WhenEmailAlreadyExists()
    {
        _otp.IsEmailVerified("user@example.com").Returns(true);
        _users.GetByEmailAsync("user@example.com").Returns(CreateUser());

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.RegisterAsync(new RegisterRequest { Email = "user@example.com", Password = "Password1" }));

        await _users.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task RegisterAsync_ThrowsConflict_WhenTheDatabaseRejectsADuplicateEmail()
    {
        _otp.IsEmailVerified("race@example.com").Returns(true);
        _users.GetByEmailAsync("race@example.com").Returns((User?)null);
        _users.When(u => u.SaveChangesAsync())
            .Do(_ => throw new DuplicateEntityException("duplicate email"));

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.RegisterAsync(new RegisterRequest { Email = "race@example.com", Password = "Password1" }));

        // The consumed verification flag is cleaned up on the losing registration too.
        _otp.Received(1).ClearVerified("race@example.com");
        _tokens.DidNotReceive().GenerateToken(Arg.Any<User>());
    }

    [Fact]
    public async Task RegisterAsync_SavesHashedPasswordAndReturnsToken_WhenRequestIsValid()
    {
        _otp.IsEmailVerified("new@example.com").Returns(true);
        _users.GetByEmailAsync("new@example.com").Returns((User?)null);
        _hasher.Hash("Password1").Returns("hashed-password");
        _tokens.GenerateToken(Arg.Any<User>()).Returns(("jwt-token", Expiry));

        var result = await _sut.RegisterAsync(new RegisterRequest
        {
            FullName = "New User",
            Email = "new@example.com",
            Password = "Password1"
        });

        await _users.Received(1).AddAsync(Arg.Is<User>(u =>
            u.Email == "new@example.com" &&
            u.PasswordHash == "hashed-password"));
        await _users.Received(1).SaveChangesAsync();

        // The verified flag is consumed by registration and must not be reusable.
        _otp.Received(1).ClearVerified("new@example.com");

        Assert.Equal("jwt-token", result.Token);
        Assert.Equal("new@example.com", result.Email);
    }


    [Fact]
    public async Task SendOtpAsync_DoesNotGenerateOrSend_WhenEmailAlreadyRegistered()
    {
        _users.GetByEmailAsync("user@example.com").Returns(CreateUser());

        // The endpoint must answer successfully (no 409) so it cannot enumerate accounts.
        await _sut.SendOtpAsync("user@example.com");

        _otp.DidNotReceive().GenerateOtp(Arg.Any<string>());
        await _email.DidNotReceive().SendAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task SendOtpAsync_PropagatesTheThrottle_AndSendsNoEmail()
    {
        _users.GetByEmailAsync("new@example.com").Returns((User?)null);
        _otp.GenerateOtp("new@example.com")
            .Returns<string>(_ => throw new TooManyRequestsException("wait", 60));

        await Assert.ThrowsAsync<TooManyRequestsException>(() => _sut.SendOtpAsync("new@example.com"));

        await _email.DidNotReceive().SendAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task SendOtpAsync_EmailsTheCode_WhenEmailIsNew()
    {
        _users.GetByEmailAsync("new@example.com").Returns((User?)null);
        _otp.GenerateOtp("new@example.com").Returns("123456");

        await _sut.SendOtpAsync("new@example.com");

        await _email.Received(1).SendAsync(
            "new@example.com",
            Arg.Any<string>(),
            Arg.Is<string>(body => body.Contains("123456")));
    }


    [Fact]
    public async Task VerifyOtpAsync_ThrowsUnauthorized_WhenCodeIsInvalid()
    {
        _otp.VerifyOtp("user@example.com", "000000").Returns(false);

        await Assert.ThrowsAsync<UnauthorizedException>(() => _sut.VerifyOtpAsync("user@example.com", "000000"));
    }

    [Fact]
    public async Task VerifyOtpAsync_Succeeds_WhenCodeIsValid()
    {
        _otp.VerifyOtp("user@example.com", "123456").Returns(true);

        var exception = await Record.ExceptionAsync(() => _sut.VerifyOtpAsync("user@example.com", "123456"));

        Assert.Null(exception);
    }
}