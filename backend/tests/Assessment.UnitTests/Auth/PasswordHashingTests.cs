using Assessment.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Assessment.UnitTests.Auth
{
    public class PasswordHashingTests
    {
        private const string Password = "correct-horse-battery";

        private readonly PasswordHasher<Employee> _hasher = new();
        private readonly Employee _employee = new() { Email = "andrii@demo.local" };

        [Fact]
        public void HashPassword_DoesNotStorePlainText()
        {
            var hash = _hasher.HashPassword(_employee, Password);

            Assert.DoesNotContain(Password, hash);
        }

        [Fact]
        public void HashPassword_SamePassword_ProducesDifferentHashes()
        {
            Assert.NotEqual(_hasher.HashPassword(_employee, Password), _hasher.HashPassword(_employee, Password));
        }

        [Fact]
        public void VerifyHashedPassword_CorrectPassword_Succeeds()
        {
            var hash = _hasher.HashPassword(_employee, Password);

            Assert.Equal(PasswordVerificationResult.Success, _hasher.VerifyHashedPassword(_employee, hash, Password));
        }

        [Theory]
        [InlineData("wrong-password")]
        [InlineData("CORRECT-HORSE-BATTERY")]
        [InlineData("")]
        public void VerifyHashedPassword_WrongPassword_Fails(string attempt)
        {
            var hash = _hasher.HashPassword(_employee, Password);

            Assert.Equal(PasswordVerificationResult.Failed, _hasher.VerifyHashedPassword(_employee, hash, attempt));
        }
    }
}
