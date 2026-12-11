using System;

namespace TaskManagement.API.Exceptions;
public class DuplicateEmailException : InvalidOperationException
{
    public DuplicateEmailException() : base("Email already registered.") { }
}