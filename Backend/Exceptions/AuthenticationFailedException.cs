using System;

namespace TaskManagement.API.Exceptions
{
    public class AuthenticationFailedException : Exception
    {
        public AuthenticationFailedException() : base("Invalid email or password.") {}
        public AuthenticationFailedException(string message) : base(message) {}
    }
}