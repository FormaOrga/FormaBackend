namespace Forma.Application.Interfaces;

public interface IOtpService
{
    string GenerateOtp(string email);
    bool VerifyOtp(string email, string otp);
    bool IsEmailVerified(string email);

    // Removes the verified flag after it has been consumed (successful registration),
    // so the same verification cannot register another account.
    void ClearVerified(string email);
}
